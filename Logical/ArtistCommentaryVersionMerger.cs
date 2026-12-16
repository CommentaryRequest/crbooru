using System.Reflection;
using CRbooru.Models;

namespace CRbooru.Logical;

public static class ArtistCommentaryVersionMerger
{
    // kinda cursed but i don't wanna write 4 methods that just do the same shit
    
    private static PropertyInfo getPropertyInfo(string propertyName)
    {
        var propertyInfo = typeof(ArtistCommentaryVersion).GetProperty(propertyName);
        return propertyInfo == null ? throw new ArgumentException($"Artist commentary property '{propertyName}' not found") : propertyInfo;
    }
    
    private static string? getLastValue(PropertyInfo propertyInfo, List<ArtistCommentaryVersion> versions, int index)
    {
        if (index < 1) {
            return (string?)propertyInfo.GetValue(versions[0]);
        }

        for (int i = index - 1; i >= 0; i--) {
            var version = versions[i];
            var value = propertyInfo.GetValue(version);
            if (value != null) {
                return (string?)value;
            }
        }

        return null;
    }

    private static void mergeProperty(string propertyName, string propertyChangedName,
        List<ArtistCommentaryVersion> versions, ArtistCommentaryVersion newVersion, ArtistCommentaryVersion result, int index)
    {
        var propertyInfo = getPropertyInfo(propertyName);
        var propertyChangedInfo = getPropertyInfo(propertyChangedName);

        // if the value didn't change, don't modify the result
        if ((bool?)propertyChangedInfo.GetValue(newVersion) != true) {
            return;
        }
        
        // set the result's value to the new version's value, mark it as changed
        var newValue = propertyInfo.GetValue(newVersion);
        propertyInfo.SetValue(result, newValue);
        propertyChangedInfo.SetValue(result, true);

        // if the new value is the same as the last value, mark it as unchanged
        var lastValue = getLastValue(propertyInfo, versions, index);
        if ((string?)propertyInfo.GetValue(result) == lastValue) {
            propertyInfo.SetValue(result, null);
            propertyChangedInfo.SetValue(result, false);
        }
    }

    public static ArtistCommentaryVersion Merge(ArtistCommentaryVersion oldVersion, ArtistCommentaryVersion newVersion,
        List<ArtistCommentaryVersion> versions)
    {
        var index = versions.IndexOf(oldVersion);
        if (index == -1) {
            throw new ArgumentException("Old version not present in versions list");
        }

        ArtistCommentaryVersion result = new(oldVersion);
        mergeProperty(nameof(ArtistCommentaryVersion.NewOriginalTitle), nameof(ArtistCommentaryVersion.OriginalTitleChanged), versions, newVersion, result, index);
        mergeProperty(nameof(ArtistCommentaryVersion.NewOriginalDescription), nameof(ArtistCommentaryVersion.OriginalDescriptionChanged), versions, newVersion, result, index);
        mergeProperty(nameof(ArtistCommentaryVersion.NewTranslatedTitle), nameof(ArtistCommentaryVersion.TranslatedTitleChanged), versions, newVersion, result, index);
        mergeProperty(nameof(ArtistCommentaryVersion.NewTranslatedDescription), nameof(ArtistCommentaryVersion.TranslatedDescriptionChanged), versions, newVersion, result, index);

        return result;
    }
}