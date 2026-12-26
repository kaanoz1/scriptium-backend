using System;
using System.Linq;
using ScriptiumBackend.Dto.Derived.Islam.Quranic.Verse;
using ScriptiumBackend.Dto.Sealed.Meaning;
using ScriptiumBackend.Dto.Sealed.Transliteration;
using ScriptiumBackend.Utils.Predefined.Model.Islam;


namespace ScriptiumBackend.Dto.Derived.Islam.Quranic.Chapter;

public static class Extensions
{
    extension(Model.Derived.Islam.Quranic.Chapter chapter)
    {
        public Complete ToCompleteDto()
        {
            ArgumentNullException.ThrowIfNull(chapter.Meanings);
            ArgumentNullException.ThrowIfNull(chapter.Transliterations);

            return new Complete()
            {
                Name = chapter.Name,
                Sequence = chapter.Sequence,
                Meanings = chapter.Meanings.Select(m => m.ToPlainDto()).ToList(),
                Transliterations = chapter.Transliterations.Select(t => t.ToPlainDto()).ToList(),
            };
        }

        public WithVerses ToChapterWithVersesDto()
        {
            ArgumentNullException.ThrowIfNull(chapter.Verses);
            ArgumentNullException.ThrowIfNull(chapter.Meanings);
            ArgumentNullException.ThrowIfNull(chapter.Transliterations);


            return new WithVerses()
            {
                Name = chapter.Name,
                Sequence = chapter.Sequence,
                Meanings = chapter.Meanings.Select(m => m.ToPlainDto()).ToList(),
                Transliterations = chapter.Transliterations.Select(t => t.ToPlainDto()).ToList(),
                Verses = chapter.Verses.Select(v => v.ToCompleteDto()).ToList()
            };
        }

        public UpToQuran ToUpToQuranDto()
        {
            ArgumentNullException.ThrowIfNull(chapter.Meanings);
            ArgumentNullException.ThrowIfNull(chapter.Transliterations);


            return new()
            {
                Meanings = chapter.Meanings.Select(m => m.ToPlainDto()).ToList(),
                Transliterations = chapter.Transliterations.Select(t => t.ToPlainDto()).ToList(),
                Name = chapter.Name,
                Sequence = chapter.Sequence,
                Scripture = new QuranPlain(),
            };
        }

        public Plain ToPlainDto()
        {
            return new()
            {
                Name = chapter.Name,
                Sequence = chapter.Sequence,
            };
        }

        public WithVerseCount ToVerseCountDto()
        {
            ArgumentNullException.ThrowIfNull(chapter.Meanings);
            ArgumentNullException.ThrowIfNull(chapter.Transliterations);
            ArgumentNullException.ThrowIfNull(chapter.Verses);

            return new()
            {
                Name = chapter.Name,
                Sequence = chapter.Sequence,
                Meanings = chapter.Meanings.Select(m => m.ToPlainDto()).ToList(),
                Transliterations = chapter.Transliterations.Select(t => t.ToPlainDto()).ToList(),

                VerseCount = chapter.Verses.Where(v => v.Number > 0).ToList().Count,
            };
        }
    }
}