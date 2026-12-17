namespace HamVillageStories {
    internal static class ResidentActivity {
        internal static Activity Current(AIAct action) {
            // Work can wrap a specific activity, such as fishing, in one or more child actions.
            for (var ai = action; ai != null && ai.IsRunning; ai = ai.child) {
                if (ai is AI_Fish) return Activity.Fishing;
                if (ai is AI_Eat) return Activity.Eating;
                if (ai is AI_PlayMusic) return Activity.Music;
                if (ai is TaskWater || ai is TaskPlow) return Activity.Farming;
                if (ai is AI_UseCrafter) return Activity.Crafting;
                if (ai is AI_Shear || ai is AI_TendAnimal) return Activity.Animals;
                if (ai is TaskClean) return Activity.Cleaning;
                if (ai is AI_Meditate) return Activity.Meditation;
                if (ai is TaskMine) return Activity.Mining;
                if (ai is TaskHarvest) return Activity.Gathering;
            }
            return Activity.None;
        }
    }
}
