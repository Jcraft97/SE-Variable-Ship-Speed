using System;
using System.Globalization;
using System.IO;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;

namespace ShipSpeedMod
{
    public static class Utilities // Things that we reference later
    {
        public const string TAG = "ShipSpeedMod:";

        public static void Log(string s)
        {
            MyLog.Default.WriteLine(TAG + " " + s);
        }
    }
    
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public partial class SpeedCommand : MySessionComponentBase
    {
        private const string SpeedSettingsFile = "SpeedSettings.xml";
        private static float storedSpeed = 100f; // Default speed limit in m/s

        public override void LoadData()
        {
            LoadStoredSpeed();
            ApplyStoredSpeed();
            Utilities.Log("Stored speed applied before grid loading: " + storedSpeed + " m/s");
        }

        public override void Init(MyObjectBuilder_SessionComponent sessionComponent)
        {
            MyAPIGateway.Utilities.MessageEnteredSender += OnMessageEnteredSender;
        }

        protected override void UnloadData()
        {
            MyAPIGateway.Utilities.MessageEnteredSender -= OnMessageEnteredSender;
        }

        private void OnMessageEnteredSender(ulong sender, string Messagetext, ref bool sendToOthers)// The message entered event handler and what in contains that we are using
        {
            
            if (!Messagetext.StartsWith("/speed ", StringComparison.OrdinalIgnoreCase))
            {
                Utilities.Log("Chat command received text=" + Messagetext);    
                return;
            }
            var valueText = Messagetext.Substring("/speed ".Length).Trim();
            float speed;

            if (!float.TryParse(valueText, out speed))
            {
                MyAPIGateway.Utilities.ShowMessage("Speed", "Usage: /speed 300");
                sendToOthers = false;
                return;
            }

            if (speed <= 0 || float.IsNaN(speed) || float.IsInfinity(speed))
            {
                MyAPIGateway.Utilities.ShowMessage("Speed", "Speed must be a positive number.");
                sendToOthers = false;
                return;
            }

            storedSpeed = speed;
            SaveStoredSpeed();
            ApplyStoredSpeed();

            MyAPIGateway.Utilities.ShowMessage(
                "ShipSpeedMod",
                $"Speed limit changed to {speed} m/s");

            sendToOthers = false;
        }

        private static void ApplyStoredSpeed()
        {
            var id = new MyDefinitionId(
                typeof(MyObjectBuilder_EnvironmentDefinition),
                "Default");

            var environment =
                MyDefinitionManager.Static.GetDefinition<MyEnvironmentDefinition>(id);

            if (environment == null)
            {
                Utilities.Log("Environment definition was not available.");
                return;
            }

            environment.SmallShipMaxSpeed = storedSpeed;
            environment.LargeShipMaxSpeed = storedSpeed;
        }

        private static void LoadStoredSpeed()
        {
            try
            {
                if (!MyAPIGateway.Utilities.FileExistsInWorldStorage(SpeedSettingsFile, typeof(SpeedCommand)))
                {
                    Utilities.Log("No saved speed setting found; using " + storedSpeed + " m/s.");
                    return;
                }

                string xml;
                using (TextReader reader = MyAPIGateway.Utilities.ReadFileInWorldStorage(SpeedSettingsFile, typeof(SpeedCommand)))
                {
                    xml = reader.ReadToEnd();
                }

                const string startTag = "<Speed>";
                const string endTag = "</Speed>";
                int start = xml.IndexOf(startTag, StringComparison.Ordinal);
                int end = start < 0 ? -1 : xml.IndexOf(endTag, start + startTag.Length, StringComparison.Ordinal);
                float loadedSpeed;

                if (start >= 0 && end > start &&
                    float.TryParse(xml.Substring(start + startTag.Length, end - start - startTag.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out loadedSpeed) &&
                    loadedSpeed > 0 && !float.IsNaN(loadedSpeed) && !float.IsInfinity(loadedSpeed))
                {
                    storedSpeed = loadedSpeed;
                    Utilities.Log("Loaded saved speed: " + storedSpeed + " m/s.");
                }
                else
                {
                    Utilities.Log("Saved speed file was invalid; using " + storedSpeed + " m/s.");
                }
            }
            catch (Exception e)
            {
                Utilities.Log("Could not load saved speed: " + e.Message);
            }
        }

        private static void SaveStoredSpeed()
        {
            try
            {
                using (TextWriter writer = MyAPIGateway.Utilities.WriteFileInWorldStorage(SpeedSettingsFile, typeof(SpeedCommand)))
                {
                    writer.WriteLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
                    writer.WriteLine("<SpeedSettings>");
                    writer.WriteLine("  <Speed>" + storedSpeed.ToString("R", CultureInfo.InvariantCulture) + "</Speed>");
                    writer.WriteLine("</SpeedSettings>");
                }
                Utilities.Log("Saved speed setting: " + storedSpeed + " m/s.");
            }
            catch (Exception e)
            {
                Utilities.Log("Could not save speed setting: " + e.Message);
                MyAPIGateway.Utilities.ShowMessage("Speed", "Speed changed for this session, but saving it failed.");
            }
        }
    }
}
