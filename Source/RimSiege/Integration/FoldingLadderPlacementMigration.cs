using System.Linq;
using ProjectZ;
using RimSiege.Raids;
using RimWorld;
using Verse;

namespace RimSiege.Integration
{
    public sealed class FoldingLadderPlacementMigration : MapComponent
    {
        private bool migrated;

        public FoldingLadderPlacementMigration(Map map) : base(map) { }

        public override void ExposeData() =>
            Scribe_Values.Look(ref migrated, "foldingLadderProjectsPlacedFromTop");

        public override void FinalizeInit()
        {
            if (migrated) return;
            migrated = true;
            if (!Api.HasFloors(map)) return;

            ThingDef ladder = SiegeDefOf.RS_AssaultLadder;
            var projects = map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint)
                .Concat(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
                .Where(thing => thing.def.entityDefToBuild == ladder).ToList();
            foreach (Thing project in projects)
            {
                Thing moving = project is Blueprint_Install install ? install.ThingToInstall : project;
                Rot4 facing = project.Rotation.Opposite;
                if (!LadderSite.FindFromFoot(project.Position, project.Rotation, map, out IntVec3 top,
                        out _, out _, allowBlocker: false, ignore: moving) ||
                    !GenConstruct.CanPlaceBlueprintAt_NewTemp(ladder, top, facing, map, thingToIgnore: moving).Accepted ||
                    top.GetThingList(map).Any(thing => GenSpawn.SpawningWipes(project.def, thing.def)))
                    continue;

                // Keep the same blueprint or frame so delivered materials and saved job references survive.
                project.DeSpawn();
                GenSpawn.Spawn(project, top, map, facing, respawningAfterLoad: true);
            }
        }
    }
}
