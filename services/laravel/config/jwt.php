<?php

return [

    'issuer' => env('IDENTITY_JWT_ISSUER', 'Dawiny.Identity'),

    'audience' => env('IDENTITY_JWT_AUDIENCE', 'Dawiny.Clients'),

    'secret' => env('IDENTITY_JWT_SECRET'),

    'algorithm' => 'HS256',

];
