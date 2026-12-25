using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Farland.Core
{
    // Stable IDs shared by territorial ownership, allegiance and the settlement model.
    // A town's natural element is independent of the country that controls it.
    public enum Country
    {
        None = 0,
        Fire = 1,
        Water = 2,
        Wind = 3,
    }

    public static class Countries
    {
        public static readonly IReadOnlyList<Country> All = Array.AsReadOnly(
            new[] { Country.Fire, Country.Water, Country.Wind }
        );

        public static bool IsNation(this Country id) =>
            id is Country.Fire or Country.Water or Country.Wind;

        public static string Name(this Country id) =>
            id switch
            {
                Country.Fire => "グレンザ",
                Country.Water => "リュネリア",
                Country.Wind => "セフィル",
                _ => "未選択",
            };

        public static string Title(this Country id) =>
            id switch
            {
                Country.Fire => "火の国",
                Country.Water => "水の国",
                Country.Wind => "風の国",
                _ => "未選択",
            };

        // The one-off enlistment allowance is separate from the public market treasury.
        public const int StartingGold = 50;
        public const int NameLimit = 8;

        // Do not allow rich text, control characters or invisible-only player names.
        static readonly Regex PlayerName = new(
            @"\A[ぁ-ゖァ-ヺ一-鿿々〇ヶーＡ-Ｚａ-ｚ０-９A-Za-z0-9]+(?:[・ -][ぁ-ゖァ-ヺ一-鿿々〇ヶーＡ-Ｚａ-ｚ０-９A-Za-z0-9]+)*\z"
        );

        public static bool ValidName(string value) =>
            !string.IsNullOrEmpty(value) && value.Length <= NameLimit && PlayerName.IsMatch(value);
    }
}
