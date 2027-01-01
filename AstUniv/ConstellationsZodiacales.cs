namespace AstUniv;

// Donnees de presentation uniquement : aucune longitude astrologique n-est
// recalculee ici et aucune precession n-est appliquee a la date du theme.
// Source astronomique : Verbunt & van Gent (2012), CDS J/A+A/544/A31.
// Les polylignes sont des liaisons schematiques deduites des descriptions
// du catalogue, pas les frontieres officielles des constellations.
// Fichier genere depuis les tables validees du generateur Almagest local.

sealed class EtoileConstellation
{
    public readonly int Numero;
    public readonly double Longitude;
    public readonly double Latitude;
    public readonly int Magnitude;

    public EtoileConstellation(int numero, double longitude, double latitude, int magnitude)
    {
        Numero = numero;
        Longitude = longitude;
        Latitude = latitude;
        Magnitude = magnitude;
    }
}

sealed class ConstellationZodiacale
{
    public readonly string Code;
    public readonly double Centre;
    public readonly EtoileConstellation[] Etoiles;
    public readonly int[][] Lignes;

    public ConstellationZodiacale(string code, double centre,
                                 EtoileConstellation[] etoiles, int[][] lignes)
    {
        Code = code;
        Centre = centre;
        Etoiles = etoiles;
        Lignes = lignes;
    }
}

static class ConstellationsZodiacales
{
    // Ordre impose : Belier, Taureau, ..., Poissons ; Centre = index * 30 + 15.
    public static readonly ConstellationZodiacale[] Toutes =
    {
        // 0 — Bélier (Ari)
        new ConstellationZodiacale("Ari", 15.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(362, 6.666666666666667, 7.333333333333333, 3),
                new EtoileConstellation(363, 7.666666666666667, 8.333333333333334, 3),
                new EtoileConstellation(364, 11.0, 7.666666666666667, 5),
                new EtoileConstellation(365, 11.5, 6.0, 5),
                new EtoileConstellation(366, 6.5, 5.5, 5),
                new EtoileConstellation(367, 17.666666666666668, 6.0, 6),
                new EtoileConstellation(368, 21.333333333333332, 4.833333333333333, 5),
                new EtoileConstellation(369, 23.833333333333332, 1.6666666666666665, 4),
                new EtoileConstellation(370, 25.333333333333332, 2.5, 4),
                new EtoileConstellation(371, 27.0, 1.8333333333333335, 4),
                new EtoileConstellation(372, 19.666666666666668, 1.5, 5),
                new EtoileConstellation(373, 18.0, -1.5, 5),
                new EtoileConstellation(374, 15.0, -5.25, 4),
            },
            new int[][]
            {
                new[] { 366, 362, 363 },
                new[] { 366, 364, 365 },
                new[] { 366, 367, 368, 369, 370, 371 },
                new[] { 367, 372, 373, 374 },
            }),
        // 1 — Taureau (Tau)
        new ConstellationZodiacale("Tau", 45.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(380, 26.333333333333332, -6.0, 4),
                new EtoileConstellation(381, 26.0, -7.25, 4),
                new EtoileConstellation(382, 24.333333333333332, -8.5, 4),
                new EtoileConstellation(383, 24.333333333333332, -9.25, 4),
                new EtoileConstellation(384, 29.666666666666668, -9.5, 5),
                new EtoileConstellation(385, 33.666666666666664, -8.0, 3),
                new EtoileConstellation(386, 36.666666666666664, -12.666666666666666, 4),
                new EtoileConstellation(387, 33.0, -14.833333333333334, 4),
                new EtoileConstellation(388, 42.166666666666664, -10.0, 4),
                new EtoileConstellation(389, 43.0, -13.0, 4),
                new EtoileConstellation(390, 39.0, -5.75, 3),
                new EtoileConstellation(391, 40.333333333333336, -4.25, 3),
                new EtoileConstellation(392, 40.833333333333336, -5.833333333333333, 3),
                new EtoileConstellation(393, 42.666666666666664, -5.166666666666667, 1),
                new EtoileConstellation(394, 41.833333333333336, -3.0, 3),
                new EtoileConstellation(395, 47.166666666666664, -4.0, 4),
                new EtoileConstellation(396, 50.333333333333336, -5.0, 5),
                new EtoileConstellation(397, 50.0, -3.5, 5),
                new EtoileConstellation(398, 57.666666666666664, -2.5, 3),
                new EtoileConstellation(399, 45.666666666666664, -0.25, 4),
                new EtoileConstellation(400, 55.666666666666664, 5.0, 3),
                new EtoileConstellation(405, 38.5, 5.0, 5),
                new EtoileConstellation(406, 38.0, 7.333333333333333, 5),
                new EtoileConstellation(407, 42.0, 3.0, 5),
                new EtoileConstellation(408, 41.666666666666664, 5.0, 5),
                new EtoileConstellation(409, 32.166666666666664, 4.5, 5),
                new EtoileConstellation(410, 32.5, 3.6666666666666665, 5),
                new EtoileConstellation(411, 33.666666666666664, 3.3333333333333335, 5),
                new EtoileConstellation(412, 33.666666666666664, 5.0, 4),
            },
            new int[][]
            {
                new[] { 380, 381, 382, 383, 384, 385 },
                new[] { 385, 386, 387 },
                new[] { 385, 388, 389 },
                new[] { 390, 391, 394, 393, 392, 390 },
                new[] { 394, 399, 400 },
                new[] { 393, 395, 396, 397, 398 },
                new[] { 405, 406, 408, 407, 405 },
                new[] { 409, 410, 411, 412, 409 },
            }),
        // 2 — Gémeaux (Gem)
        new ConstellationZodiacale("Gem", 75.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(424, 83.33333333333333, 9.5, 2),
                new EtoileConstellation(425, 86.66666666666667, 6.25, 2),
                new EtoileConstellation(426, 76.66666666666667, 10.0, 4),
                new EtoileConstellation(427, 78.66666666666667, 7.333333333333333, 4),
                new EtoileConstellation(428, 82.0, 5.5, 4),
                new EtoileConstellation(430, 86.66666666666667, 2.6666666666666665, 4),
                new EtoileConstellation(431, 81.66666666666667, 2.6666666666666665, 5),
                new EtoileConstellation(432, 83.16666666666667, 0.3333333333333333, 5),
                new EtoileConstellation(433, 73.0, 1.5, 3),
                new EtoileConstellation(434, 78.25, -2.5, 3),
                new EtoileConstellation(435, 81.66666666666667, -0.5, 3),
                new EtoileConstellation(436, 81.66666666666667, -6.0, 3),
                new EtoileConstellation(437, 66.5, -1.5, 4),
                new EtoileConstellation(438, 68.5, -1.25, 4),
                new EtoileConstellation(439, 70.16666666666667, -3.5, 4),
                new EtoileConstellation(440, 72.0, -7.5, 3),
                new EtoileConstellation(441, 74.66666666666667, -10.5, 4),
            },
            new int[][]
            {
                new[] { 426, 427, 424, 428, 431, 433, 437, 438 },
                new[] { 433, 439 },
                new[] { 425, 430, 432, 435, 434, 440 },
                new[] { 435, 436, 441 },
            }),
        // 3 — Cancer (Cnc)
        new ConstellationZodiacale("Cnc", 105.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(450, 97.66666666666667, 1.25, 4),
                new EtoileConstellation(451, 98.0, -1.1666666666666667, 4),
                new EtoileConstellation(452, 100.33333333333333, 2.6666666666666665, 4),
                new EtoileConstellation(453, 101.33333333333333, -0.16666666666666666, 4),
                new EtoileConstellation(454, 106.5, -5.5, 4),
                new EtoileConstellation(455, 98.33333333333333, 11.833333333333334, 4),
                new EtoileConstellation(456, 92.66666666666667, 1.0, 5),
                new EtoileConstellation(457, 97.16666666666667, -7.5, 4),
            },
            new int[][]
            {
                new[] { 450, 452, 453, 451, 450 },
                new[] { 456, 450, 455 },
                new[] { 457, 451, 454 },
            }),
        // 4 — Lion (Leo)
        new ConstellationZodiacale("Leo", 135.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(462, 108.33333333333333, 10.0, 4),
                new EtoileConstellation(463, 111.16666666666667, 7.5, 4),
                new EtoileConstellation(464, 114.33333333333333, 12.0, 3),
                new EtoileConstellation(465, 114.16666666666667, 9.5, 3),
                new EtoileConstellation(466, 120.16666666666667, 11.0, 3),
                new EtoileConstellation(467, 122.16666666666667, 8.5, 2),
                new EtoileConstellation(468, 120.66666666666667, 4.5, 3),
                new EtoileConstellation(469, 122.5, 0.16666666666666666, 1),
                new EtoileConstellation(470, 123.5, -1.8333333333333335, 4),
                new EtoileConstellation(471, 120.0, -0.25, 5),
                new EtoileConstellation(472, 117.33333333333333, 0.0, 5),
                new EtoileConstellation(473, 114.16666666666667, -3.6666666666666665, 5),
                new EtoileConstellation(474, 117.33333333333333, -4.166666666666667, 4),
                new EtoileConstellation(475, 122.5, -4.25, 4),
                new EtoileConstellation(476, 129.16666666666666, -0.16666666666666666, 4),
                new EtoileConstellation(477, 127.0, 4.0, 6),
                new EtoileConstellation(479, 132.16666666666666, 2.3333333333333335, 6),
                new EtoileConstellation(481, 134.16666666666666, 13.666666666666666, 2),
                new EtoileConstellation(482, 134.33333333333334, 11.166666666666666, 5),
                new EtoileConstellation(483, 136.33333333333334, 9.666666666666666, 3),
                new EtoileConstellation(484, 140.33333333333334, 5.833333333333333, 3),
                new EtoileConstellation(485, 141.66666666666666, 1.25, 4),
                new EtoileConstellation(486, 144.66666666666666, -0.8333333333333334, 4),
                new EtoileConstellation(487, 147.5, -3.1666666666666665, 5),
                new EtoileConstellation(488, 144.5, 11.833333333333334, 1),
            },
            new int[][]
            {
                new[] { 462, 463, 465, 464, 466, 467, 468, 469 },
                new[] { 469, 470, 476, 477, 479, 483, 484, 485, 486, 487 },
                new[] { 467, 481, 482, 483, 488 },
                new[] { 469, 471, 472, 473 },
                new[] { 470, 475, 474 },
            }),
        // 5 — Vierge (Vir)
        new ConstellationZodiacale("Vir", 165.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(497, 146.33333333333334, 4.25, 5),
                new EtoileConstellation(498, 146.0, 5.666666666666667, 5),
                new EtoileConstellation(499, 150.66666666666666, 8.0, 5),
                new EtoileConstellation(500, 150.5, 5.5, 5),
                new EtoileConstellation(501, 149.0, 0.16666666666666666, 3),
                new EtoileConstellation(502, 158.25, 1.1666666666666667, 3),
                new EtoileConstellation(503, 163.16666666666666, 2.8333333333333335, 3),
                new EtoileConstellation(504, 167.5, 2.8333333333333335, 5),
                new EtoileConstellation(505, 171.0, 1.6666666666666665, 4),
                new EtoileConstellation(506, 164.33333333333334, 8.5, 3),
                new EtoileConstellation(507, 158.16666666666666, 13.5, 5),
                new EtoileConstellation(508, 160.16666666666666, 11.666666666666666, 6),
                new EtoileConstellation(509, 162.16666666666666, 15.166666666666666, 3),
                new EtoileConstellation(510, 176.66666666666666, -2.0, 1),
                new EtoileConstellation(511, 174.83333333333334, 8.666666666666666, 3),
                new EtoileConstellation(512, 176.33333333333334, 3.3333333333333335, 5),
                new EtoileConstellation(513, 177.25, 0.16666666666666666, 6),
                new EtoileConstellation(514, 180.0, 1.5, 4),
                new EtoileConstellation(515, 178.0, -3.0, 5),
                new EtoileConstellation(516, 181.66666666666666, -1.5, 5),
                new EtoileConstellation(517, 178.0, 8.5, 5),
                new EtoileConstellation(518, 186.66666666666666, 7.5, 4),
                new EtoileConstellation(519, 187.33333333333334, 2.6666666666666665, 4),
                new EtoileConstellation(520, 188.33333333333334, 11.666666666666666, 4),
                new EtoileConstellation(521, 190.0, 0.5, 4),
                new EtoileConstellation(522, 192.66666666666666, 9.833333333333334, 4),
            },
            new int[][]
            {
                new[] { 498, 497, 500, 499 },
                new[] { 501, 502, 503, 504, 505 },
                new[] { 507, 508, 509 },
                new[] { 501, 506, 509 },
                new[] { 506, 511, 510 },
                new[] { 511, 512, 513, 515, 516, 521 },
                new[] { 512, 514, 515 },
                new[] { 511, 517, 518, 520, 522 },
                new[] { 518, 519, 521 },
            }),
        // 6 — Balance (Lib)
        new ConstellationZodiacale("Lib", 195.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(529, 198.0, 0.6666666666666666, 2),
                new EtoileConstellation(530, 197.0, 2.5, 5),
                new EtoileConstellation(531, 202.16666666666666, 8.833333333333334, 2),
                new EtoileConstellation(532, 197.66666666666666, 8.5, 5),
                new EtoileConstellation(533, 204.0, -1.6666666666666665, 4),
                new EtoileConstellation(534, 201.33333333333334, 1.25, 4),
                new EtoileConstellation(535, 207.83333333333334, 4.75, 4),
                new EtoileConstellation(536, 213.0, 3.5, 4),
            },
            new int[][]
            {
                new[] { 530, 529, 533, 534 },
                new[] { 532, 531, 535, 536 },
                new[] { 529, 534, 531 },
            }),
        // 7 — Scorpion (Sco)
        new ConstellationZodiacale("Sco", 225.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(546, 216.33333333333334, 1.3333333333333333, 3),
                new EtoileConstellation(547, 215.66666666666666, -1.6666666666666665, 3),
                new EtoileConstellation(548, 215.66666666666666, -5.0, 3),
                new EtoileConstellation(549, 216.0, -7.833333333333333, 3),
                new EtoileConstellation(550, 217.0, 1.6666666666666665, 4),
                new EtoileConstellation(551, 216.33333333333334, 0.5, 4),
                new EtoileConstellation(552, 220.66666666666666, -3.75, 3),
                new EtoileConstellation(553, 222.66666666666666, -4.0, 2),
                new EtoileConstellation(554, 224.5, -5.5, 3),
                new EtoileConstellation(555, 219.33333333333334, -6.5, 5),
                new EtoileConstellation(556, 220.66666666666666, -6.666666666666667, 5),
                new EtoileConstellation(557, 228.5, -11.0, 3),
                new EtoileConstellation(558, 228.83333333333334, -15.0, 3),
                new EtoileConstellation(560, 230.16666666666666, -18.666666666666668, 4),
                new EtoileConstellation(561, 233.16666666666666, -19.5, 3),
                new EtoileConstellation(562, 238.16666666666666, -18.833333333333332, 3),
                new EtoileConstellation(563, 240.5, -16.666666666666668, 3),
                new EtoileConstellation(564, 239.0, -15.166666666666666, 3),
                new EtoileConstellation(565, 237.5, -13.333333333333334, 3),
                new EtoileConstellation(566, 237.0, -13.5, 4),
            },
            new int[][]
            {
                new[] { 546, 550, 552, 553 },
                new[] { 548, 549, 555, 556, 553 },
                new[] { 547, 551, 552 },
                new[] { 553, 554, 557, 558, 560, 561, 562, 563, 564, 565 },
                new[] { 564, 566 },
            }),
        // 8 — Sagittaire (Sgr)
        new ConstellationZodiacale("Sgr", 255.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(570, 244.5, -6.5, 3),
                new EtoileConstellation(571, 247.66666666666666, -6.5, 3),
                new EtoileConstellation(572, 248.0, -10.833333333333334, 3),
                new EtoileConstellation(573, 249.0, -1.5, 3),
                new EtoileConstellation(574, 246.66666666666666, 2.8333333333333335, 4),
                new EtoileConstellation(575, 255.33333333333334, -3.1666666666666665, 3),
                new EtoileConstellation(576, 253.0, -3.5, 4),
                new EtoileConstellation(578, 255.66666666666666, 2.1666666666666665, 4),
                new EtoileConstellation(579, 257.6666666666667, 1.5, 4),
                new EtoileConstellation(580, 259.1666666666667, 2.0, 4),
                new EtoileConstellation(581, 261.3333333333333, 2.8333333333333335, 5),
                new EtoileConstellation(582, 262.3333333333333, 4.5, 4),
                new EtoileConstellation(583, 262.8333333333333, 6.5, 4),
                new EtoileConstellation(585, 269.5, 5.833333333333333, 5),
                new EtoileConstellation(587, 262.6666666666667, -1.8333333333333335, 5),
                new EtoileConstellation(588, 264.8333333333333, -2.8333333333333335, 4),
                new EtoileConstellation(589, 260.0, -2.5, 5),
                new EtoileConstellation(590, 257.6666666666667, -4.5, 4),
                new EtoileConstellation(591, 256.3333333333333, -6.75, 3),
                new EtoileConstellation(592, 257.6666666666667, -23.0, 2),
                new EtoileConstellation(593, 257.0, -18.0, 2),
                new EtoileConstellation(594, 246.66666666666666, -13.0, 3),
                new EtoileConstellation(595, 267.3333333333333, -13.5, 3),
                new EtoileConstellation(596, 266.8333333333333, -20.166666666666668, 3),
                new EtoileConstellation(597, 267.6666666666667, -4.833333333333333, 5),
                new EtoileConstellation(598, 268.8333333333333, -4.833333333333333, 5),
                new EtoileConstellation(599, 268.8333333333333, -5.833333333333333, 5),
                new EtoileConstellation(600, 269.6666666666667, -6.5, 5),
            },
            new int[][]
            {
                new[] { 570, 571, 576 },
                new[] { 574, 573, 571, 572, 594 },
                new[] { 575, 578, 579, 580 },
                new[] { 575, 590, 591, 593, 592 },
                new[] { 580, 581, 582, 583, 585, 598, 600, 599, 597, 589, 587, 590 },
                new[] { 587, 588, 595, 596 },
                new[] { 597, 598, 600, 599, 597 },
            }),
        // 9 — Capricorne (Cap)
        new ConstellationZodiacale("Cap", 285.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(601, 277.3333333333333, 7.333333333333333, 3),
                new EtoileConstellation(602, 277.6666666666667, 6.666666666666667, 6),
                new EtoileConstellation(603, 277.3333333333333, 5.0, 3),
                new EtoileConstellation(604, 275.0, 8.0, 6),
                new EtoileConstellation(605, 279.0, 0.75, 6),
                new EtoileConstellation(606, 278.6666666666667, 1.75, 6),
                new EtoileConstellation(607, 278.8333333333333, 1.5, 6),
                new EtoileConstellation(608, 276.1666666666667, 0.6666666666666666, 5),
                new EtoileConstellation(609, 281.6666666666667, 3.8333333333333335, 6),
                new EtoileConstellation(610, 281.8333333333333, 0.8333333333333334, 5),
                new EtoileConstellation(611, 281.6666666666667, -8.666666666666666, 4),
                new EtoileConstellation(612, 280.8333333333333, -6.5, 4),
                new EtoileConstellation(613, 286.6666666666667, -7.666666666666667, 4),
                new EtoileConstellation(614, 290.1666666666667, -6.833333333333333, 4),
                new EtoileConstellation(615, 290.3333333333333, -6.0, 5),
                new EtoileConstellation(616, 288.5, -4.25, 5),
                new EtoileConstellation(617, 286.6666666666667, -4.0, 5),
                new EtoileConstellation(618, 286.6666666666667, -2.8333333333333335, 5),
                new EtoileConstellation(619, 286.6666666666667, 0.0, 4),
                new EtoileConstellation(620, 291.0, -0.8333333333333334, 4),
                new EtoileConstellation(621, 293.3333333333333, -4.75, 4),
                new EtoileConstellation(622, 295.0, -4.5, 4),
                new EtoileConstellation(623, 294.8333333333333, -2.1666666666666665, 3),
                new EtoileConstellation(624, 296.3333333333333, -2.0, 3),
                new EtoileConstellation(625, 296.8333333333333, 0.3333333333333333, 4),
                new EtoileConstellation(626, 298.6666666666667, 0.0, 5),
                new EtoileConstellation(627, 297.6666666666667, 2.8333333333333335, 5),
                new EtoileConstellation(628, 298.6666666666667, 4.333333333333333, 5),
            },
            new int[][]
            {
                new[] { 604, 603, 602, 601 },
                new[] { 608, 606, 605, 607, 609, 610 },
                new[] { 612, 611, 613, 614, 615, 621, 622, 623, 624, 625, 626 },
                new[] { 610, 619, 618, 617, 616, 613 },
                new[] { 619, 620, 627, 628 },
                new[] { 623, 624, 627 },
            }),
        // 10 — Verseau (Aqr)
        new ConstellationZodiacale("Aqr", 315.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(629, 300.3333333333333, 15.75, 5),
                new EtoileConstellation(630, 306.3333333333333, 11.0, 3),
                new EtoileConstellation(631, 305.1666666666667, 9.666666666666666, 5),
                new EtoileConstellation(632, 296.5, 8.833333333333334, 3),
                new EtoileConstellation(633, 297.3333333333333, 6.25, 5),
                new EtoileConstellation(634, 287.6666666666667, 5.5, 3),
                new EtoileConstellation(635, 286.1666666666667, 8.0, 4),
                new EtoileConstellation(636, 284.6666666666667, 8.666666666666666, 3),
                new EtoileConstellation(637, 309.5, 8.75, 3),
                new EtoileConstellation(638, 311.6666666666667, 10.75, 3),
                new EtoileConstellation(639, 312.0, 9.0, 3),
                new EtoileConstellation(640, 313.3333333333333, 8.5, 3),
                new EtoileConstellation(641, 306.1666666666667, 3.0, 4),
                new EtoileConstellation(643, 308.6666666666667, -0.8333333333333334, 4),
                new EtoileConstellation(644, 301.6666666666667, -1.6666666666666665, 4),
                new EtoileConstellation(645, 303.1666666666667, 0.25, 6),
                new EtoileConstellation(646, 311.6666666666667, -7.5, 3),
                new EtoileConstellation(647, 311.3333333333333, -5.0, 4),
                new EtoileConstellation(648, 304.6666666666667, -5.666666666666667, 5),
                new EtoileConstellation(649, 308.3333333333333, -10.0, 5),
                new EtoileConstellation(650, 307.8333333333333, -9.0, 5),
                new EtoileConstellation(651, 315.0, 2.0, 4),
                new EtoileConstellation(652, 314.8333333333333, 0.16666666666666666, 4),
                new EtoileConstellation(653, 317.6666666666667, -1.1666666666666667, 4),
                new EtoileConstellation(654, 320.0, -0.5, 4),
                new EtoileConstellation(655, 320.5, -1.6666666666666665, 4),
                new EtoileConstellation(656, 319.0, -3.5, 4),
                new EtoileConstellation(657, 319.8333333333333, -4.166666666666667, 4),
                new EtoileConstellation(658, 320.8333333333333, -8.25, 5),
                new EtoileConstellation(659, 322.6666666666667, -11.0, 5),
                new EtoileConstellation(660, 323.1666666666667, -10.833333333333334, 5),
                new EtoileConstellation(661, 321.6666666666667, -14.0, 5),
                new EtoileConstellation(662, 322.1666666666667, -14.75, 5),
                new EtoileConstellation(663, 323.1666666666667, -15.666666666666666, 5),
                new EtoileConstellation(664, 317.0, -14.166666666666666, 4),
                new EtoileConstellation(665, 318.3333333333333, -15.75, 4),
                new EtoileConstellation(666, 317.5, -15.0, 4),
                new EtoileConstellation(667, 311.8333333333333, -14.75, 4),
                new EtoileConstellation(668, 312.3333333333333, -15.333333333333334, 4),
                new EtoileConstellation(669, 313.1666666666667, -14.0, 4),
                new EtoileConstellation(670, 307.0, -20.333333333333332, 1),
            },
            new int[][]
            {
                new[] { 636, 635, 634, 632, 629, 630, 637, 638 },
                new[] { 630, 631, 641, 643, 646, 647 },
                new[] { 632, 633, 644, 645, 648, 650, 649 },
                new[] { 638, 639, 640, 651, 652, 653, 654, 655, 656, 657, 658, 659, 660 },
                new[] { 660, 663, 662, 661, 664, 665, 666, 669, 668, 667, 670 },
            }),
        // 11 — Poissons (Psc)
        new ConstellationZodiacale("Psc", 345.0,
            new EtoileConstellation[]
            {
                new EtoileConstellation(674, 321.6666666666667, 9.25, 4),
                new EtoileConstellation(675, 324.1666666666667, 7.5, 4),
                new EtoileConstellation(676, 326.0, 9.333333333333334, 4),
                new EtoileConstellation(677, 328.1666666666667, 9.5, 4),
                new EtoileConstellation(678, 330.6666666666667, 7.5, 4),
                new EtoileConstellation(679, 326.0, 4.5, 4),
                new EtoileConstellation(680, 329.6666666666667, 3.5, 4),
                new EtoileConstellation(681, 336.0, 6.333333333333333, 4),
                new EtoileConstellation(682, 341.0, 5.75, 6),
                new EtoileConstellation(683, 343.0, 3.75, 6),
                new EtoileConstellation(684, 347.1666666666667, 2.25, 4),
                new EtoileConstellation(685, 350.5, 1.1666666666666667, 4),
                new EtoileConstellation(686, 353.0, -0.16666666666666666, 4),
                new EtoileConstellation(688, 353.0, -5.0, 6),
                new EtoileConstellation(689, 356.5, -2.3333333333333335, 4),
                new EtoileConstellation(690, 358.6666666666667, -4.666666666666667, 4),
                new EtoileConstellation(691, 0.6666666666666666, -7.75, 4),
                new EtoileConstellation(692, 2.5, -8.5, 3),
                new EtoileConstellation(693, 0.5, -1.6666666666666665, 4),
                new EtoileConstellation(694, 0.16666666666666666, 1.8333333333333335, 5),
                new EtoileConstellation(695, 0.6666666666666666, 5.333333333333333, 3),
                new EtoileConstellation(696, 0.5, 9.0, 4),
                new EtoileConstellation(697, 2.0, 21.75, 5),
                new EtoileConstellation(698, 1.6666666666666665, 21.666666666666668, 5),
                new EtoileConstellation(699, 358.6666666666667, 20.0, 6),
                new EtoileConstellation(700, 357.6666666666667, 19.833333333333332, 6),
                new EtoileConstellation(701, 357.0, 20.333333333333332, 6),
                new EtoileConstellation(702, 355.6666666666667, 14.333333333333334, 4),
                new EtoileConstellation(703, 356.3333333333333, 13.25, 4),
                new EtoileConstellation(704, 357.6666666666667, 12.0, 4),
                new EtoileConstellation(705, 2.1666666666666665, 17.0, 4),
                new EtoileConstellation(706, 359.8333333333333, 15.333333333333334, 4),
                new EtoileConstellation(707, 0.0, 11.75, 4),
            },
            new int[][]
            {
                new[] { 674, 675, 677, 681 },
                new[] { 674, 676, 678, 680, 679, 675 },
                new[] { 681, 682, 683, 684, 685, 686, 688, 689, 690, 691, 692 },
                new[] { 692, 693, 694, 695, 696 },
                new[] { 696, 707, 704, 703, 702, 699, 697, 698, 701, 700, 699 },
                new[] { 705, 706, 707 },
            }),
    };
}
