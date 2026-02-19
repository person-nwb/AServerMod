using System;
using System.Text.RegularExpressions;
using AServerMod.Framework;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace AServerMod
{
    /// <summary>The mod entry point.</summary>
    internal sealed class ModEntry : Mod
    {
        bool clientPaused = false;

        ModConfig modConfig;

        bool isAutomating;

        readonly SDate eggFestival = new(13, "spring");
        readonly SDate dayAfterEggFestival = new(14, "spring");
        readonly SDate flowerDance = new(24, "spring");
        readonly SDate luau = new(11, "summer");
        readonly SDate danceOfJellies = new(28, "summer");
        readonly SDate stardewValleyFair = new(16, "fall");
        readonly SDate spiritsEve = new(27, "fall");
        readonly SDate festivalOfIce = new(8, "winter");
        readonly SDate feastOfWinterStar = new(25, "winter");
        readonly SDate grampasGhost = new(1, "spring", 3);

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper) {
            modConfig = Helper.ReadConfig<ModConfig>();

            helper.ConsoleCommands.Add("server", "Toggle headless 'auto mode' on/off", ToggleAutoMode);

            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
            helper.Events.GameLoop.ReturnedToTitle += OnReturnToTitle;
            helper.Events.Display.MenuChanged += OnMenuChanged;
            helper.Events.GameLoop.OneSecondUpdateTicked += OnOneSecondUpdateTicked;
            helper.Events.GameLoop.TimeChanged += OnTimeChanged;
        }

        /*********
        ** Private methods
        *********/
        private void ToggleAutoMode(string command, string[] args) {
            if (Context.IsWorldReady) {
                isAutomating = !isAutomating;

                Game1.displayHUD = true;

                Monitor.Log("Auto mode " + (isAutomating ? "on" : "off") + "!", LogLevel.Info);
                Game1.addHUDMessage(new HUDMessage("Auto mode " + (isAutomating ? "on" : "off") + "!"));
                Game1.chatBox.addInfoMessage("The host " + (isAutomating ? "is in automatic mode" : "has returned") + "!");
            }
        }

        private void OnSaveLoaded(object sender, SaveLoadedEventArgs e) {
            if (Game1.IsServer) {
                Game1.options.pauseWhenOutOfFocus = false;

                isAutomating = true;
                Game1.chatBox.addInfoMessage("The host is in automatic mode!");
                Monitor.Log("Auto mode on!", LogLevel.Info);
            } else {
                isAutomating = false;
            }
        }

        private void OnReturnToTitle(object sender, ReturnedToTitleEventArgs e) {
            isAutomating = false;
            clientPaused = false;
        }

        private void OnMenuChanged(object sender, MenuChangedEventArgs e) {
            if (isAutomating) {
                // Auto Clicks Shipping Menu
                // Adapted from Always_On_Server
                if (e.NewMenu is ShippingMenu) {
                    Helper.Reflection.GetMethod(Game1.activeClickableMenu, "okClicked").Invoke();
                }
            }
        }

        private void OnOneSecondUpdateTicked(object sender, OneSecondUpdateTickedEventArgs e) {
            if (!clientPaused) {
                // Automatically pause game when no players online
                // Adapted from Always_On_Server
                if (isAutomating) {
                    // Farmer.timeWentToBed.Value always 0 when awake (see GameLocation.cs line 11347 to 11362)
                    if (Game1.otherFarmers.Count >= 1 || Game1.timeOfDay >= 2600 || Game1.player.timeWentToBed.Value != 0) {
                        Game1.netWorldState.Value.IsPaused = false;
                    } else {
                        Game1.netWorldState.Value.IsPaused = true;
                    }
                } else {
                    Game1.netWorldState.Value.IsPaused = false;
                }

                // Automatically sleeps when all players in bed after TimeUntilCanSkipDay
                // Adapted from AutoHideHost
                if (isAutomating) {
                    List<Farmer> onlineFarmhands = Game1.getOnlineFarmers().Where(farmer => farmer.UniqueMultiplayerID != Game1.player.UniqueMultiplayerID).ToList();
                    // Farmer.timeWentToBed.Value always 0 when awake (see GameLocation.cs line 11347 to 11362)
                    bool allFarmhandsInBed = onlineFarmhands.All(farmhand => farmhand.timeWentToBed.Value != 0);

                    if (Game1.timeOfDay >= modConfig.TimeUntilCanSkipDay && allFarmhandsInBed) {

                        if (!Game1.player.isInBed.Value) {
                            Game1.chatBox.addInfoMessage("Everyone is sleeping, now is my time to sleep too!");
                        }

                        Sleep();
                    }
                }
            } else {
                Game1.netWorldState.Value.IsPaused = true;
            }
        }

        private void OnTimeChanged(object sender, TimeChangedEventArgs e) {
            if (Game1.timeOfDay >= 2600 && isAutomating) {
                Sleep();
            }

            // Might have bugs when time is changed through commands or other mods
            if (Game1.timeOfDay == Math.Round(Math.Ceiling((double)modConfig.TimeUntilCanSkipDay / 100) * 100)) {
                Game1.chatBox.addInfoMessage("I can go to bed now!");
            }
        }

        private void Sleep() {
            WarpToBed();

            Helper.Reflection.GetMethod(Game1.currentLocation, "startSleep").Invoke();
            Game1.displayHUD = true;
        }

        private void WarpToBed() {
            int bedX;
            int bedY;

            if (modConfig.BedCoordinates.HasValue) {
                (bedX, bedY) = modConfig.BedCoordinates.Value;
            } else {
                (bedX, bedY) = Game1.player.HouseUpgradeLevel switch {
                    0 => (9, 9),
                    1 => (21, 4),
                    2 => (27, 13),
                    _ => (0, 0), 
                };
            }

            Game1.warpFarmer("FarmHouse", bedX, bedY, false);
        }
    }
}