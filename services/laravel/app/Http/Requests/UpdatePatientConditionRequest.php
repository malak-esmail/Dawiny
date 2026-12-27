<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;
use App\Models\PatientProfile;

class UpdatePatientConditionRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        $userId = $this->attributes->get('identity_user_id');

        $profileId = PatientProfile::where('user_id', $userId)->value('id');

        $conditionId = $this->route('id');

        return [
            'condition_code' => ['sometimes', 'nullable', 'string', 'max:50'],

            'condition_name' => [
                'sometimes',
                'required',
                'string',
                'max:150',
                Rule::unique('patient_conditions', 'condition_name')
                    ->where('patient_profile_id', $profileId)
                    ->ignore($conditionId),
            ],

            'details' => ['sometimes', 'nullable', 'string', 'max:5000'],
        ];
    }
}
