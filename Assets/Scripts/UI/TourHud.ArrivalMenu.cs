using UnityEngine;

namespace Roadster
{
    public sealed partial class TourHud
    {
        enum ArrivalPage { Home, Destinations, WorldMap, Garage, Multiplayer, Exit, Ended }
        ArrivalPage arrivalPage;

        void ShowArrivalMenu()
        {
            if (arrivalPage != ArrivalPage.Home && Event.current.type == EventType.KeyDown &&
                Event.current.keyCode == KeyCode.Escape)
            {
                arrivalPage = ArrivalPage.Home;
                Event.current.Use();
            }
            float x = Mathf.Clamp(width * .04f, 16, 48);
            float y = (height - 526) * .5f;
            if (arrivalPage == ArrivalPage.Home)
            {
                HomeMenu(x, y);
                return;
            }

            ArrivalGlass(new Rect(x, y, 436, 526));
            if (Action(arrivalPage == ArrivalPage.Ended ? "HOME" : "BACK", new Rect(x + 23, y + 19, 94, 35), false))
            {
                arrivalPage = ArrivalPage.Home;
                return;
            }
            switch (arrivalPage)
            {
                case ArrivalPage.Destinations: Destinations(x, y); break;
                case ArrivalPage.WorldMap: WorldMenu(x, y); break;
                case ArrivalPage.Garage: GarageMenu(x, y); break;
                case ArrivalPage.Multiplayer:
                    Label("Multiplayer", x + 23, y + 80, 390, 40, heading);
#if UNITY_WEBGL && !UNITY_EDITOR
                    Label("Open Friends & races to create a room or join by code.", x + 23, y + 125, 392, 26, paragraph);
                    if (Action("OPEN LOBBY", new Rect(x + 23, y + 178, 205, 43))) game.Rooms.OpenLobby();
#else
                    Label("Online sessions are available in the Web build.", x + 23, y + 125, 392, 26, paragraph);
#endif
                    break;
                case ArrivalPage.Exit:
                    Label("Exit Roadster?", x + 23, y + 80, 390, 40, heading);
                    Label("Your audio, touch and paint settings are saved.", x + 23, y + 126, 390, 29, paragraph);
                    if (Action("EXIT", new Rect(x + 23, y + 181, 160, 42)))
                    {
                        arrivalPage = ArrivalPage.Ended;
                        game.ExitTour();
                    }
                    break;
                case ArrivalPage.Ended:
                    Label("Session ended", x + 23, y + 80, 390, 42, heading);
                    Label("Close this tab or return to the menu.", x + 23, y + 124, 390, 29, paragraph);
                    break;
            }
        }

        void HomeMenu(float x, float y)
        {
            ArrivalGlass(new Rect(x, y, 382, 526));
            Label("ROADSTER", x + 20, y + 20, 356, 79, title);
            Label("WORLD TOUR", x + 24, y + 94, 332, 40, heading);
            Fill(new Rect(x + 24, y + 152, 334, 1), Rule);
            HomeAction("PLAY", ArrivalPage.Destinations, x, y + 174, true);
            HomeAction("WORLD MAP", ArrivalPage.WorldMap, x, y + 228);
            HomeAction("GARAGE", ArrivalPage.Garage, x, y + 282);
            HomeAction("MULTIPLAYER", ArrivalPage.Multiplayer, x, y + 336);
            if (Action("SETTINGS", new Rect(x + 24, y + 390, 334, 44), false)) game.OpenAudioSettings();
            HomeAction("EXIT", ArrivalPage.Exit, x, y + 444);
        }

        void HomeAction(string label, ArrivalPage destination, float x, float y, bool primary = false)
        {
            if (!Action(label, new Rect(x + 24, y, 334, 44), primary)) return;
            arrivalPage = destination;
            if (destination == ArrivalPage.Multiplayer) game.Rooms.JoinMultiplayer();
        }

        static void ArrivalGlass(Rect area)
        {
            Fill(area, new Color(.015f, .048f, .071f, .79f));
            Fill(new Rect(area.x, area.y, area.width, 1), Sky);
        }

        void WorldMenu(float x, float y)
        {
            Label("Switzerland", x + 23, y + 75, 390, 42, heading);
            Label("Bernese Alps · Zürich Quarter · Lucerne Old Town", x + 23, y + 119, 390, 30, paragraph);
            Rect map = new(x + 23, y + 161, 390, 246);
            Fill(map, new Color(.006f, .037f, .054f, .75f));
            Map(map);
            if (Action("CHOOSE DESTINATION", new Rect(x + 23, y + 449, 231, 43))) arrivalPage = ArrivalPage.Destinations;
        }

        void GarageMenu(float x, float y)
        {
            Label("Roadster", x + 23, y + 76, 390, 41, heading);
            Label("Exterior paint", x + 23, y + 124, 390, 30, paragraph);
            for (int i = 0; i < game.Rooms.PaintCount; i++)
            {
                Rect tile = new(x + 23 + i % 3 * 133, y + 172 + i / 3 * 83, 124, 72);
                Rect chip = new(tile.x + 8, tile.y + 12, 24, 46);
                if (Action(game.Rooms.PaintLabel(i).ToUpperInvariant(),
                    tile, i == game.Rooms.PaintIndex)) game.Rooms.SelectPaint(i);
                Fill(chip, game.Rooms.PaintSwatch(i));
            }
            if (Action("CHOOSE DESTINATION", new Rect(x + 23, y + 449, 231, 43))) arrivalPage = ArrivalPage.Destinations;
        }
    }
}
