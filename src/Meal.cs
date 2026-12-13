using System;
using System.Globalization;
using System.IO;

internal sealed class Meal
{
    private readonly string directory;
    private readonly string path;
    private string lastMeal;
    internal bool ThreeMeals=true;
    private static readonly string[] Names={"","Breakfast","Lunch","Dinner"};
    private static readonly int[] Hours={0,9,14,20};

    internal Meal() : this(Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "Data"))
    {
    }

    internal Meal(string directory)
    {
        this.directory = directory;
        path = Path.Combine(directory, "last-meal.txt");
        try
        {
            lastMeal = File.ReadAllText(path).Trim();
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    private static string Day(DateTime now)
    {
        return now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // Slots increase through the day. Missing breakfast never unlocks two lunches.
    private int Slot(DateTime now)
    {
        if(!ThreeMeals) return now.Hour>=13?2:0;
        for(int i=3;i>0;i--) if(now.Hour>=Hours[i])return i;
        return 0;
    }

    private int LastSlot(DateTime now)
    {
        string day=Day(now);
        if(lastMeal==day)return 2;  // The previous version only served lunch.
        for(int i=1;i<=3;i++)if(lastMeal==day+"|"+Names[i])return i;
        return 0;
    }

    internal bool Ready(DateTime now)
    {
        int previous=LastSlot(now);
        return Slot(now)>previous && (ThreeMeals || previous==0);
    }

    internal string Name(DateTime now) { return Names[Slot(now)]; }
    internal DateTime Start(DateTime now)
    {
        return now.Date.AddHours(ThreeMeals?Hours[Slot(now)]:13);
    }
    internal string MenuLabel(DateTime now)
    {
        if(Ready(now))return "Feed "+Name(now).ToLowerInvariant();
        int previous=LastSlot(now);
        if(!ThreeMeals)return previous==0?"Meal at 1 pm":"Fed today";
        if(previous==0)return "Breakfast at 9 am";
        if(previous==1)return "Lunch at 2 pm";
        if(previous==2)return "Dinner at 8 pm";
        return "Fed today";
    }

    internal bool TryFeed(DateTime now)
    {
        if (!Ready(now)) return false;

        Directory.CreateDirectory(directory);
        string pending = Path.Combine(directory, Path.GetRandomFileName());
        // Count a late single meal as dinner if the schedule changes afterwards.
        string today=Day(now)+"|"+Names[now.Hour>=20?3:Slot(now)];
        try
        {
            File.WriteAllText(pending, today);
            if (File.Exists(path))
                File.Replace(pending, path, null);
            else
                File.Move(pending, path);
            lastMeal = today;
            return true;
        }
        finally
        {
            File.Delete(pending);
        }
    }
}
