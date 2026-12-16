using UnityEngine;

namespace Zaliczenie
{
    public enum LevelObstacle
    {
        Tentacle,
        Spikes
    }

    public enum LevelEnemy
    {
        Bat,
        Trent,
        Skeleton,
        SkeletonThrowing,
        Ghost,
        HauntedArmor,
        Skull,
        Spider
    }

    public class LevelConfig
    {
        public int ScreenCount;
        public Color Ground;
        public Color Dirt;
        public Color Platform;
        public int[] KindPattern;
        public LevelObstacle Obstacle;
        public LevelEnemy GroundEnemy;
        public LevelEnemy AirEnemy;
        public LevelEnemy[] Roster;

        static readonly int[] Level1Pattern = { 1, 9, 2, 12, 6, 11, 13, 3, 7, 16, 10, 4, 5, 14, 8, 15 };
        static readonly int[] Level2Pattern = { 4, 5, 14, 15, 3, 8, 10, 16, 7, 2, 11, 12, 1, 9, 13, 6 };
        static readonly int[] Level3Pattern = { 16, 6, 10, 8, 13, 15, 2, 14, 11, 7, 1, 9, 3, 12, 4, 5 };

        static readonly LevelEnemy[] Level3Roster =
        {
            LevelEnemy.Ghost,
            LevelEnemy.HauntedArmor,
            LevelEnemy.Skull,
            LevelEnemy.Spider
        };

        public static LevelConfig ForLevel(int level)
        {
            if (level == 2)
            {
                return new LevelConfig
                {
                    ScreenCount = 36,
                    Ground = new Color(0.42f, 0.36f, 0.28f),
                    Dirt = new Color(0.20f, 0.15f, 0.11f),
                    Platform = new Color(0.52f, 0.44f, 0.32f),
                    KindPattern = Level2Pattern,
                    Obstacle = LevelObstacle.Spikes,
                    GroundEnemy = LevelEnemy.Skeleton,
                    AirEnemy = LevelEnemy.SkeletonThrowing
                };
            }

            if (level == 3)
            {
                return new LevelConfig
                {
                    ScreenCount = 32,
                    Ground = new Color(0.16f, 0.26f, 0.24f),
                    Dirt = new Color(0.07f, 0.11f, 0.13f),
                    Platform = new Color(0.22f, 0.36f, 0.32f),
                    KindPattern = Level3Pattern,
                    Obstacle = LevelObstacle.Tentacle,
                    GroundEnemy = LevelEnemy.HauntedArmor,
                    AirEnemy = LevelEnemy.Ghost,
                    Roster = Level3Roster
                };
            }

            return new LevelConfig
            {
                ScreenCount = 45,
                Ground = new Color(0.32f, 0.20f, 0.48f),
                Dirt = new Color(0.14f, 0.08f, 0.22f),
                Platform = new Color(0.38f, 0.24f, 0.56f),
                KindPattern = Level1Pattern,
                Obstacle = LevelObstacle.Tentacle,
                GroundEnemy = LevelEnemy.Trent,
                AirEnemy = LevelEnemy.Bat
            };
        }

        public LevelEnemy EnemyAt(int screen, int slot)
        {
            if (Roster != null && Roster.Length > 0)
            {
                int index = screen + slot * 3;
                if (index < 0)
                    index = -index;
                return Roster[index % Roster.Length];
            }

            return slot == 0 ? GroundEnemy : AirEnemy;
        }

        public static bool Flies(LevelEnemy enemy)
        {
            return enemy == LevelEnemy.Bat
                || enemy == LevelEnemy.Ghost
                || enemy == LevelEnemy.Skull;
        }

        public int KindFor(int index)
        {
            if (index <= 0 || index >= ScreenCount - 1)
                return 0;

            if (KindPattern == null || KindPattern.Length == 0)
                return 1;

            int wrapped = index % KindPattern.Length;
            if (wrapped < 0)
                wrapped += KindPattern.Length;
            return KindPattern[wrapped];
        }

        public static int Mix(int level, int screen, int salt)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + level;
                h = h * 31 + screen;
                h = h * 31 + salt;
                h ^= h << 13;
                h ^= h >> 17;
                h ^= h << 5;
                if (h == int.MinValue)
                    return 0;
                if (h < 0)
                    h = -h;
                return h;
            }
        }

        public static float Range(int screen, int salt, float min, float max)
        {
            int mixed = Mix(LevelProgress.CurrentLevel, screen, salt);
            float t = (mixed % 10000) / 9999f;
            return min + (max - min) * t;
        }

        public static bool Passed(int screen, int salt, float threshold)
        {
            return Range(screen, salt, 0f, 1f) > threshold;
        }
    }
}
