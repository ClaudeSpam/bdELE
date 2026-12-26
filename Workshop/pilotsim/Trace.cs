using System; using UnityEngine; using BDArmory.Avionics;
static partial class P { static bool trace; static void T_trace() { trace = true; Duel(SimPlane.All[0], SimPlane.All[0], 1, 1, out string how); Console.WriteLine(how); trace = false; } }
