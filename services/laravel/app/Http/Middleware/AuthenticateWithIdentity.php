<?php

namespace App\Http\Middleware;

use App\Services\Auth\JwtVerifier;
use Closure;
use Illuminate\Http\Request;
use Symfony\Component\HttpFoundation\Response;
use Throwable;

class AuthenticateWithIdentity
{
    public function __construct(
        private JwtVerifier $jwtVerifier
    ) {}

    public function handle(Request $request, Closure $next): Response
    {
        $token = $request->bearerToken();

        if (!$token) {
            return response()->json([
                'success' => false,
                'message' => 'Unauthenticated.',
            ], 401);
        }

        try {
            $payload = $this->jwtVerifier->verify($token);

            $request->attributes->set('identity_user_id', $payload->sub);

        } catch (Throwable $exception) {

            logger()->warning('JWT verification failed', [
                'exception_class' => get_class($exception),
                'reason' => $exception->getMessage(),
            ]);

            return response()->json([
                'success' => false,
                'message' => 'Invalid or expired token.',
            ], 401);
        }

        return $next($request);
    }
}
