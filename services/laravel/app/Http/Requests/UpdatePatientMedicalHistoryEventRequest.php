<?php

namespace App\Http\Requests;

use App\Models\PatientProfile;
use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;
use Illuminate\Validation\Validator;

class UpdatePatientMedicalHistoryEventRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        return [
            'event_type' => [
                'sometimes',
                'required',
                Rule::in(['surgery', 'hospitalization', 'treatment']),
            ],

            'description' => [
                'sometimes',
                'required',
                'string',
                'max:5000',
            ],

            'occurred_on' => [
                'sometimes',
                'nullable',
                'date_format:Y-m-d',
                'before_or_equal:' . now('Africa/Cairo')->toDateString(),
                Rule::prohibitedIf(fn () => $this->filled('occurred_year')),
            ],

            'occurred_year' => [
                'sometimes',
                'nullable',
                'integer',
                'between:1900,' . now('Africa/Cairo')->year,
                Rule::prohibitedIf(fn () => $this->filled('occurred_on')),
            ],

            'notes' => [
                'sometimes',
                'nullable',
                'string',
                'max:5000',
            ],
        ];
    }

    public function after(): array
    {
        return [
            function (Validator $validator) {
                if ($validator->errors()->isNotEmpty()) {
                    return;
                }

                $userId = $this->attributes->get('identity_user_id');

                $profile = PatientProfile::where('user_id', $userId)->first();

                $event = $profile?->medicalHistoryEvents()
                    ->where('id', $this->route('id'))
                    ->first();

                if (!$event) {
                    return;
                }

                $occurredOn = $this->exists('occurred_on')
                    ? $this->input('occurred_on')
                    : $event->occurred_on?->format('Y-m-d');

                $occurredYear = $this->exists('occurred_year')
                    ? $this->input('occurred_year')
                    : $event->occurred_year;

                if ($occurredOn !== null && $occurredYear !== null) {
                    $field = $this->exists('occurred_year')
                        ? 'occurred_year'
                        : 'occurred_on';

                    $validator->errors()->add(
                        $field,
                        'You cannot provide both occurred_on and occurred_year.'
                    );
                }
            },
        ];
    }
}
