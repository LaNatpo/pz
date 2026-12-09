using System.Collections.Generic;
using UnityEngine;

namespace Zaliczenie
{
    public class LetterBag : MonoBehaviour
    {
        // Настройки 1-го уровня
        public const int Level1TargetCount = 8;
        public const string Level1Answer = "HEART";
        public const string Level1Riddle = "I beat without a drum, I race without legs, and I stop only when your story ends";
        static readonly char[] Level1Guaranteed = { 'H', 'E', 'A', 'R', 'T' };
        static readonly char[] Level1Decoy = { 'H', 'E', 'A', 'R', 'T', 'S', 'O', 'L', 'M', 'N' };

        // Настройки 2-го уровня
        public const int Level2TargetCount = 8;
        public const string Level2Answer = "BRAVE";
        public const string Level2Riddle = "I stand tall when fear is near and step forward into the unknown";
        static readonly char[] Level2Guaranteed = { 'B', 'R', 'A', 'V', 'E' };
        static readonly char[] Level2Decoy = { 'B', 'R', 'A', 'V', 'E', 'S', 'T', 'O', 'N', 'E' };

        public static int TargetCount => LevelProgress.CurrentLevel == 2 ? Level2TargetCount : Level1TargetCount;
        public static string Answer => LevelProgress.CurrentLevel == 2 ? Level2Answer : Level1Answer;
        public static string Riddle => LevelProgress.CurrentLevel == 2 ? Level2Riddle : Level1Riddle;

        static char[] ActiveGuaranteed => LevelProgress.CurrentLevel == 2 ? Level2Guaranteed : Level1Guaranteed;
        static char[] ActiveDecoy => LevelProgress.CurrentLevel == 2 ? Level2Decoy : Level1Decoy;

        public static LetterBag Instance { get; private set; }

        readonly List<char> collected = new List<char>();
        int nextGuaranteedIndex;

        public int Count => collected.Count;
        public bool IsFull => collected.Count >= TargetCount;
        public bool Solved { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResetBag();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ResetBag()
        {
            collected.Clear();
            nextGuaranteedIndex = 0;
            Solved = false;
        }

        public char NextSpawnLetter()
        {
            char missing = FindFirstMissingAnswerLetter();
            if (missing != '\0')
            {
                char[] guaranteed = ActiveGuaranteed;
                if (nextGuaranteedIndex < guaranteed.Length)
                {
                    char next = guaranteed[nextGuaranteedIndex++];
                    return next;
                }
                return missing;
            }

            char[] decoy = ActiveDecoy;
            return decoy[Random.Range(0, decoy.Length)];
        }

        char FindFirstMissingAnswerLetter()
        {
            string targetWord = Answer;
            for (int i = 0; i < targetWord.Length; i++)
            {
                char needed = char.ToUpper(targetWord[i]);
                if (!collected.Contains(needed))
                    return needed;
            }
            return '\0';
        }

        public char Get(int index)
        {
            if (index < 0 || index >= collected.Count)
                return '\0';

            return collected[index];
        }

        public bool TryAdd(char letter)
        {
            if (IsFull)
                return false;

            char upper = char.ToUpper(letter);

            // Не даём забить последние слоты рюкзака лишними буквами, если ещё не собраны все буквы ответа
            int remainingSlotsAfterAdd = TargetCount - (collected.Count + 1);
            int missingDistinctCount = CountMissingDistinctAnswerLetters(upper);
            if (remainingSlotsAfterAdd < missingDistinctCount)
                return false;

            collected.Add(upper);
            return true;
        }

        int CountMissingDistinctAnswerLetters(char candidateAdding)
        {
            string targetWord = Answer;
            int missing = 0;
            for (int i = 0; i < targetWord.Length; i++)
            {
                char needed = char.ToUpper(targetWord[i]);
                bool hasInBag = collected.Contains(needed) || needed == candidateAdding;
                if (!hasInBag)
                    missing++;
            }
            return missing;
        }

        public void MarkSolved()
        {
            Solved = true;
            LevelLayout.Completed = true;
        }
    }
}