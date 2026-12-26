using UnityEngine;

namespace BDArmory.Avionics
{
    /// <summary>
    /// Gives actions of a one-piece aircraft their action group the first time the part is placed; after that the player's own choice counts.
    /// set: module:action:group, or module:action:group:text, where text must be in the name of the moving surface. Several, parted by semicolons.
    /// </summary>
    public class ModuleELEGroups : PartModule
    {
        [KSPField] public string set = ""; [KSPField(isPersistant = true)] public bool done = false;
        public override void OnStart(StartState state)
        {
            if (done || set == "") return; done = true;
            foreach (var s in set.Split(';'))
            {
                var w = s.Trim().Split(':'); if (w.Length < 3 || !System.Enum.TryParse(w[2], out KSPActionGroup g)) continue;
                foreach (PartModule m in part.Modules)
                {
                    if (m.moduleName != w[0] || w.Length > 3 && !(m is ModuleControlSurface c && c.transformName.Contains(w[3]))) continue;
                    var a = m.Actions[w[1]]; if (a != null && a.actionGroup == KSPActionGroup.None) a.actionGroup = g;
                }
            }
        }
    }
}
