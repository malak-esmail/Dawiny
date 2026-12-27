<?php

namespace App\Services\Auth;

use Firebase\JWT\JWT;
use Firebase\JWT\Key;
use UnexpectedValueException;
use RuntimeException;

class JwtVerifier
{
    public function verify(string $token): object
    {
        $secret = config('jwt.secret');

        if (empty($secret)) {
            throw new RuntimeException('JWT secret is not configured.');
        }

        $decoded = JWT::decode(
            $token,
            new Key($secret, config('jwt.algorithm'))
        );

        if (($decoded->iss ?? null) !== config('jwt.issuer')) {
            throw new UnexpectedValueException('Invalid token issuer.');
        }

        $audience = $decoded->aud ?? null;
        $validAudiences = is_array($audience) ? $audience : [$audience];

        if (!in_array(config('jwt.audience'), $validAudiences, true)) {
            throw new UnexpectedValueException('Invalid token audience.');
        }

        $userId = $decoded->sub ?? null;

        if (!is_string($userId) || !preg_match(
            '/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i',
            $userId
        )) {
            throw new UnexpectedValueException('Invalid user identifier.');
        }

        if (! isset($decoded->exp)) {
            throw new UnexpectedValueException('Token has no expiry.');
        }
        
        return $decoded;
    }
}
