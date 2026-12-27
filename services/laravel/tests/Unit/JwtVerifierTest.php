<?php

namespace Tests\Unit;

use App\Services\Auth\JwtVerifier;
use Firebase\JWT\JWT;
use PHPUnit\Framework\Attributes\DataProvider;
use Tests\TestCase;
use UnexpectedValueException;

class JwtVerifierTest extends TestCase
{
    private const SECRET = 'test-secret-that-is-long-enough-for-hs256-signing';

    protected function setUp(): void
    {
        parent::setUp();

        config([
            'jwt.secret' => self::SECRET,
            'jwt.algorithm' => 'HS256',
            'jwt.issuer' => 'test-issuer',
            'jwt.audience' => 'test-audience',
        ]);
    }

    private function token(array $override = [], string $secret = self::SECRET): string
    {
        $claims = array_merge([
            'sub' => '11111111-1111-4111-8111-111111111111',
            'iss' => 'test-issuer',
            'aud' => 'test-audience',
            'exp' => time() + 3600,
        ], $override);

        // A null value removes the claim.
        return JWT::encode(array_filter($claims, fn ($v) => $v !== null), $secret, 'HS256');
    }

    public function test_valid_token_is_accepted(): void
    {
        $payload = (new JwtVerifier)->verify($this->token());

        $this->assertSame('11111111-1111-4111-8111-111111111111', $payload->sub);
    }

    public function test_wrong_signature_is_rejected(): void
    {
        $this->expectException(UnexpectedValueException::class);

        (new JwtVerifier)->verify($this->token([], 'another-secret-that-is-also-long-enough-123'));
    }

    public static function badClaims(): array
    {
        return [
            'wrong issuer' => [['iss' => 'someone-else']],
            'wrong audience' => [['aud' => 'other-app']],
            'expired' => [['exp' => 1]],
            'no expiry' => [['exp' => null]],
        ];
    }

    #[DataProvider('badClaims')]
    public function test_bad_claims_are_rejected(array $override): void
    {
        $this->expectException(UnexpectedValueException::class);

        (new JwtVerifier)->verify($this->token($override));
    }
}
