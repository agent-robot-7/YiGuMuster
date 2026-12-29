using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.InputSystem;
using YiGuMuster;

internal static partial class Scenarios
{
    private static void CheckMusterKey(){KeyChecks.Run();}
    private static class KeyChecks
    {
        private static readonly HashSet<InputKey> heldKeys=new HashSet<InputKey>();
        private static InputKey justPressed;
        private static bool FakePress(InputKey __0,ref bool __result)
        {
            __result=__0==justPressed;
            return false;
        }
        private static bool FakeHeld(InputKey __0,ref bool __result)
        {
            __result=heldKeys.Contains(__0);
            return false;
        }
        internal static void Run()
        {
            // Replace only the native keyboard for this short-lived offline test process.
            var test=new Harmony("yigu.muster.test.keyboard");
            try
            {
                test.Patch(AccessTools.Method(typeof(Input),"IsKeyPressed"),prefix:new HarmonyMethod(typeof(KeyChecks),"FakePress"));
                test.Patch(AccessTools.Method(typeof(Input),"IsKeyDown"),prefix:new HarmonyMethod(typeof(KeyChecks),"FakeHeld"));
                heldKeys.Add(InputKey.F8);
                justPressed=InputKey.F8;
                Check(MusterBehavior.MusterKeyPressed(),"bare F8");
                justPressed=InputKey.Invalid;
                Check(!MusterBehavior.MusterKeyPressed(),"do not repeat on hold");
                justPressed=InputKey.F5;
                Check(!MusterBehavior.MusterKeyPressed(),"do not intercept quicksave");
                justPressed=InputKey.F8;
                foreach(var ctrl in new[]{InputKey.LeftControl,InputKey.RightControl})
                foreach(var shift in new[]{InputKey.LeftShift,InputKey.RightShift})
                foreach(var alt in new[]{InputKey.LeftAlt,InputKey.RightAlt})
                {
                    heldKeys.Clear();heldKeys.Add(shift);
                    Check(!MusterBehavior.MusterKeyPressed(),"shift alone ignored");
                    heldKeys.Add(ctrl);
                    Check(MusterBehavior.MusterKeyPressed(),"classic menu chord preserved");
                    heldKeys.Remove(shift);
                    Check(MusterBehavior.MusterKeyPressed(),"old shortcut preserved");
                    heldKeys.Add(alt);
                    Check(!MusterBehavior.MusterKeyPressed(),"ctrl-alt ignored");
                    heldKeys.Remove(ctrl);
                    Check(!MusterBehavior.MusterKeyPressed(),"alt ignored");
                }
                heldKeys.Clear();
                justPressed=InputKey.O;
                Check(MusterBehavior.MusterKeyPressed(),"letter O on its own");
                foreach(var mod in new[]{InputKey.LeftControl,InputKey.RightControl,InputKey.LeftShift,
                    InputKey.RightShift,InputKey.LeftAlt,InputKey.RightAlt})
                {
                    heldKeys.Clear();heldKeys.Add(mod);
                    Check(!MusterBehavior.MusterKeyPressed(),"no modified O");
                }
                heldKeys.Clear();heldKeys.Add(InputKey.O);
                foreach(var other in new[]{InputKey.Invalid,InputKey.I,InputKey.P,InputKey.M,InputKey.D0,InputKey.F5})
                {
                    justPressed=other;
                    Check(!MusterBehavior.MusterKeyPressed(),"leave existing key alone: "+other);
                }
                Console.WriteLine("PASS: O, F8, no hold repeat, modifiers, I/P/M and F5 via simulated input.");
            }
            finally
            {
                heldKeys.Clear();
                test.UnpatchAll("yigu.muster.test.keyboard");
            }
        }
    }
}
