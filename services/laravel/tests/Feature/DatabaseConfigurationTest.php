<?php

namespace Tests\Feature;

use Illuminate\Support\Facades\DB;
use Tests\TestCase;

class DatabaseConfigurationTest extends TestCase
{
    public function test_testing_environment_uses_the_dedicated_test_database(): void
    {
        $this->assertSame('pgsql', config('database.default'));

        $this->assertSame(
            'dawiny_core_test',
            config('database.connections.pgsql.database')
        );

        $result = DB::selectOne('SELECT current_database() AS database_name');

        $this->assertSame('dawiny_core_test', $result->database_name);
    }
}
