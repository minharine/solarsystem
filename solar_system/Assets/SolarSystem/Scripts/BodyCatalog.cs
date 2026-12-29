using UnityEngine;

namespace SolarSystem
{
    /// <summary>Static facts about one body. Real values; display scaling happens in SolarSystemSim.</summary>
    public class BodyInfo
    {
        public string Id, Name, Kind, Summary, Texture;
        public float RadiusKm;
        public Color Color = Color.white;      // orbit line and label
        public Color Tint = Color.white;       // multiplied with the surface texture
        public Color Atmosphere = Color.clear;
        public Vector2 PoleRaDec;              // north pole, J2000 equatorial degrees
        public float RotationHours;            // negative = retrograde around that pole
        public double[] Elements, Rates;       // a[AU] e I L longPeri longNode, and change per century
        public string[] Facts;                 // label, value, label, value...
        public Vector2 Ring;                   // inner, outer in planet radii
        public MoonInfo[] Moons = new MoonInfo[0];
    }

    public class MoonInfo
    {
        public string Id, Name, Summary;
        public float RadiusKm, Distance;       // Distance: display distance in planet radii (compressed)
        public double PeriodDays;              // negative = retrograde
        public Color Tint = Color.white;
        public string[] Facts;
    }

    public static class BodyCatalog
    {
        static Color C(int hex, float a = 1) =>
            new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f, a);

        public static readonly BodyInfo Sun = new BodyInfo
        {
            Id = "sun", Name = "태양", Kind = "항성", Texture = "2k_sun", RadiusKm = 695700, Color = C(0xFFC46B),
            PoleRaDec = new Vector2(286.13f, 63.87f), RotationHours = 609.1f,
            Summary = "태양계 전체 질량의 약 99.86%를 차지하는 별. 중심부에서 수소가 헬륨으로 핵융합하며 빛과 열을 낸다.",
            Facts = new[] { "지름", "1,391,400 km", "질량", "지구의 약 333,000배", "표면 온도", "약 5,500 °C", "중심 온도", "약 1,500만 °C", "자전 주기", "약 25일 (적도)", "나이", "약 46억 년" }
        };

        // Orbital elements: JPL "Approximate Positions of the Planets", valid 1800-2050 AD.
        public static readonly BodyInfo[] Planets =
        {
            new BodyInfo
            {
                Id = "mercury", Name = "수성", Kind = "암석 행성", Texture = "2k_mercury", RadiusKm = 2439.7f, Color = C(0xB9AFA6),
                PoleRaDec = new Vector2(281.01f, 61.41f), RotationHours = 1407.6f,
                Elements = new[] { 0.38709927, 0.20563593, 7.00497902, 252.25032350, 77.45779628, 48.33076593 },
                Rates = new[] { 0.00000037, 0.00001906, -0.00594749, 149472.67411175, 0.16047689, -0.12534081 },
                Summary = "가장 작고 태양에 가장 가까운 행성. 대기가 거의 없어 낮과 밤의 온도 차가 600 °C에 이른다.",
                Facts = new[] { "지름", "4,879 km", "공전 주기", "88일", "자전 주기", "58.6일", "자전축 기울기", "0.03°", "온도", "-180 ~ 430 °C", "위성", "없음" }
            },
            new BodyInfo
            {
                Id = "venus", Name = "금성", Kind = "암석 행성", Texture = "2k_venus_atmosphere", RadiusKm = 6051.8f, Color = C(0xE8C27A),
                Atmosphere = C(0xFFD58A, 0.55f), PoleRaDec = new Vector2(272.76f, 67.16f), RotationHours = -5832.5f,
                Elements = new[] { 0.72333566, 0.00677672, 3.39467605, 181.97909950, 131.60246718, 76.67984255 },
                Rates = new[] { 0.00000390, -0.00004107, -0.00078890, 58517.81538729, 0.00268329, -0.27769418 },
                Summary = "두꺼운 이산화탄소 대기의 온실 효과로 가장 뜨거운 행성. 다른 행성과 반대로 자전하며, 하루가 1년보다 길다.",
                Facts = new[] { "지름", "12,104 km", "공전 주기", "224.7일", "자전 주기", "243일 (역행)", "자전축 기울기", "177.4°", "평균 온도", "약 465 °C", "위성", "없음" }
            },
            new BodyInfo
            {
                Id = "earth", Name = "지구", Kind = "암석 행성", Texture = "2k_earth_daymap", RadiusKm = 6371, Color = C(0x6FB4FF),
                Atmosphere = C(0x5AA8FF, 0.8f), PoleRaDec = new Vector2(0, 90), RotationHours = 23.9345f,
                Elements = new[] { 1.00000261, 0.01671123, -0.00001531, 100.46457166, 102.93768193, 0.0 },
                Rates = new[] { 0.00000562, -0.00004392, -0.01294668, 35999.37244981, 0.32327364, 0.0 },
                Summary = "표면의 71%가 바다로 덮인, 지금까지 생명이 확인된 유일한 천체. 밤이 된 쪽에서 도시 불빛을 볼 수 있다.",
                Facts = new[] { "지름", "12,742 km", "공전 주기", "365.26일", "자전 주기", "23시간 56분", "자전축 기울기", "23.4°", "평균 온도", "약 15 °C", "위성", "1개" },
                Moons = new[]
                {
                    new MoonInfo { Id = "moon", Name = "달", RadiusKm = 1737.4f, Distance = 2.1f, PeriodDays = 27.321661,
                        Summary = "지구의 유일한 자연 위성. 자전과 공전 주기가 같아 늘 같은 면이 지구를 향한다.",
                        Facts = new[] { "지름", "3,475 km", "공전 주기", "27.3일", "지구와의 거리", "약 384,400 km" } }
                }
            },
            new BodyInfo
            {
                Id = "mars", Name = "화성", Kind = "암석 행성", Texture = "2k_mars", RadiusKm = 3389.5f, Color = C(0xE57B4F),
                Atmosphere = C(0xE8A070, 0.25f), PoleRaDec = new Vector2(317.68f, 52.89f), RotationHours = 24.6229f,
                Elements = new[] { 1.52371034, 0.09339410, 1.84969142, -4.55343205, -23.94362959, 49.55953891 },
                Rates = new[] { 0.00001847, 0.00007882, -0.00813131, 19140.30268499, 0.44441088, -0.29257343 },
                Summary = "산화철 먼지로 붉게 보이는 행성. 태양계에서 가장 높은 화산인 올림퍼스산(약 22 km)이 있다.",
                Facts = new[] { "지름", "6,779 km", "공전 주기", "687일", "자전 주기", "24시간 37분", "자전축 기울기", "25.2°", "평균 온도", "약 -63 °C", "위성", "2개" }
            },
            new BodyInfo
            {
                Id = "jupiter", Name = "목성", Kind = "가스 행성", Texture = "2k_jupiter", RadiusKm = 69911, Color = C(0xE0B48A),
                Atmosphere = C(0xE8C8A0, 0.2f), PoleRaDec = new Vector2(268.06f, 64.50f), RotationHours = 9.925f,
                Elements = new[] { 5.20288700, 0.04838624, 1.30439695, 34.39644051, 14.72847983, 100.47390909 },
                Rates = new[] { -0.00011607, -0.00013253, -0.00183714, 3034.74612775, 0.21252668, 0.20469106 },
                Summary = "태양계에서 가장 큰 행성. 대적점은 지구보다 큰 소용돌이로, 백 년 넘게 관측되고 있다.",
                Facts = new[] { "지름", "139,820 km", "공전 주기", "11.86년", "자전 주기", "9시간 56분", "자전축 기울기", "3.1°", "구름층 온도", "약 -110 °C", "위성", "90개 이상" },
                Moons = new[]
                {
                    new MoonInfo { Id = "io", Name = "이오", RadiusKm = 1821.6f, Distance = 1.55f, PeriodDays = 1.769138, Tint = C(0xFFE27A),
                        Summary = "태양계에서 화산 활동이 가장 활발한 천체.", Facts = new[] { "지름", "3,643 km", "공전 주기", "1.77일", "목성과의 거리", "약 421,800 km" } },
                    new MoonInfo { Id = "europa", Name = "유로파", RadiusKm = 1560.8f, Distance = 1.9f, PeriodDays = 3.551181, Tint = C(0xFFF4E4),
                        Summary = "얼음 껍질 아래에 바다가 있을 것으로 추정되는 위성.", Facts = new[] { "지름", "3,122 km", "공전 주기", "3.55일", "목성과의 거리", "약 671,000 km" } },
                    new MoonInfo { Id = "ganymede", Name = "가니메데", RadiusKm = 2634.1f, Distance = 2.35f, PeriodDays = 7.154553, Tint = C(0xD8C8B4),
                        Summary = "태양계에서 가장 큰 위성. 수성보다 지름이 크다.", Facts = new[] { "지름", "5,268 km", "공전 주기", "7.15일", "목성과의 거리", "약 1,070,000 km" } },
                    new MoonInfo { Id = "callisto", Name = "칼리스토", RadiusKm = 2410.3f, Distance = 2.85f, PeriodDays = 16.689017, Tint = C(0x9C8C7C),
                        Summary = "표면이 충돌구로 빽빽하게 덮인 오래된 위성.", Facts = new[] { "지름", "4,821 km", "공전 주기", "16.7일", "목성과의 거리", "약 1,883,000 km" } }
                }
            },
            new BodyInfo
            {
                Id = "saturn", Name = "토성", Kind = "가스 행성", Texture = "2k_saturn", RadiusKm = 58232, Color = C(0xEAD6A2),
                Atmosphere = C(0xF0DDB0, 0.2f), PoleRaDec = new Vector2(40.59f, 83.54f), RotationHours = 10.656f, Ring = new Vector2(1.28f, 2.41f),
                Elements = new[] { 9.53667594, 0.05386179, 2.48599187, 49.95424423, 92.59887831, 113.66242448 },
                Rates = new[] { -0.00125060, -0.00050991, 0.00193609, 1222.49362201, -0.41897216, -0.28867794 },
                Summary = "얼음과 암석 조각으로 이루어진 거대한 고리를 가진 행성. 평균 밀도가 물보다 낮다.",
                Facts = new[] { "지름", "116,460 km", "공전 주기", "29.4년", "자전 주기", "10시간 39분", "자전축 기울기", "26.7°", "구름층 온도", "약 -140 °C", "위성", "270개 이상" },
                Moons = new[]
                {
                    new MoonInfo { Id = "titan", Name = "타이탄", RadiusKm = 2574.7f, Distance = 2.95f, PeriodDays = 15.945, Tint = C(0xF0B860),
                        Summary = "짙은 대기와 액체 메탄 호수를 가진 위성.", Facts = new[] { "지름", "5,149 km", "공전 주기", "15.9일", "토성과의 거리", "약 1,222,000 km" } }
                }
            },
            new BodyInfo
            {
                Id = "uranus", Name = "천왕성", Kind = "얼음 행성", Texture = "2k_uranus", RadiusKm = 25362, Color = C(0x9FE3E6),
                Atmosphere = C(0x9FE8F0, 0.35f), PoleRaDec = new Vector2(257.31f, -15.18f), RotationHours = -17.24f,
                Elements = new[] { 19.18916464, 0.04725744, 0.77263783, 313.23810451, 170.95427630, 74.01692503 },
                Rates = new[] { -0.00196176, -0.00004397, -0.00242939, 428.48202785, 0.40805281, 0.04240589 },
                Summary = "자전축이 거의 누워 있어 옆으로 구르듯 공전하는 행성. 극지방에서는 낮과 밤이 각각 약 42년씩 이어진다.",
                Facts = new[] { "지름", "50,724 km", "공전 주기", "84년", "자전 주기", "17시간 14분 (역행)", "자전축 기울기", "97.8°", "구름층 온도", "약 -195 °C", "위성", "28개 이상" },
                Moons = new[]
                {
                    new MoonInfo { Id = "titania", Name = "티타니아", RadiusKm = 788.4f, Distance = 2.2f, PeriodDays = -8.706, Tint = C(0xD8CCC4),
                        Summary = "천왕성에서 가장 큰 위성.", Facts = new[] { "지름", "1,577 km", "공전 주기", "8.7일", "천왕성과의 거리", "약 436,000 km" } }
                }
            },
            new BodyInfo
            {
                Id = "neptune", Name = "해왕성", Kind = "얼음 행성", Texture = "2k_neptune", RadiusKm = 24622, Color = C(0x6C8CFF),
                Atmosphere = C(0x6090FF, 0.45f), PoleRaDec = new Vector2(299.36f, 43.46f), RotationHours = 16.11f,
                Elements = new[] { 30.06992276, 0.00859048, 1.77004347, -55.12002969, 44.96476227, 131.78422574 },
                Rates = new[] { 0.00026291, 0.00005105, 0.00035372, 218.45945325, -0.32241464, -0.00508664 },
                Summary = "태양에서 가장 먼 행성. 최고 시속 2,000 km에 이르는 태양계에서 가장 빠른 바람이 분다.",
                Facts = new[] { "지름", "49,244 km", "공전 주기", "164.8년", "자전 주기", "16시간 6분", "자전축 기울기", "28.3°", "구름층 온도", "약 -200 °C", "위성", "16개 이상" },
                Moons = new[]
                {
                    new MoonInfo { Id = "triton", Name = "트리톤", RadiusKm = 1353.4f, Distance = 2.2f, PeriodDays = -5.877, Tint = C(0xF4DCD0),
                        Summary = "행성의 자전과 반대로 도는 큰 위성. 해왕성에 붙잡힌 천체로 여겨진다.", Facts = new[] { "지름", "2,707 km", "공전 주기", "5.9일 (역행)", "해왕성과의 거리", "약 354,800 km" } }
                }
            },
            new BodyInfo
            {
                Id = "pluto", Name = "명왕성", Kind = "왜소행성", Texture = "2k_moon", RadiusKm = 1188.3f, Color = C(0xC9A58A), Tint = C(0xF2D2B4),
                PoleRaDec = new Vector2(132.99f, -6.16f), RotationHours = 153.29f,
                Elements = new[] { 39.48211675, 0.24882730, 17.14001206, 238.92903833, 224.06891629, 110.30393684 },
                Rates = new[] { -0.00031596, 0.00005170, 0.00004818, 145.20780515, -0.04062942, -0.01183482 },
                Summary = "2006년 왜소행성으로 재분류된 카이퍼대 천체. 궤도가 17° 기울어 있고, 한동안 해왕성보다 태양에 가까워지기도 한다.",
                Facts = new[] { "지름", "2,377 km", "공전 주기", "248년", "자전 주기", "6.4일", "자전축 기울기", "122.5°", "평균 온도", "약 -225 °C", "위성", "5개" },
                Moons = new[]
                {
                    new MoonInfo { Id = "charon", Name = "카론", RadiusKm = 606, Distance = 2.6f, PeriodDays = 6.387, Tint = C(0xC8C0BC),
                        Summary = "명왕성 지름의 절반에 이르는 위성. 서로 같은 면을 마주 보며 돈다.", Facts = new[] { "지름", "1,212 km", "공전 주기", "6.4일", "명왕성과의 거리", "약 19,600 km" } }
                }
            }
        };
    }
}
