namespace Zaliczenie
{
    public static class LevelProgress
    {
        public static int CurrentLevel = 1;

        public static void AdvanceToNextLevel()
        {
            if (CurrentLevel < 2)
                CurrentLevel++;
            LevelLayout.Completed = false;
        }

        public static void ResetToFirstLevel()
        {
            CurrentLevel = 1;
            LevelLayout.Completed = false;
        }
    }
}