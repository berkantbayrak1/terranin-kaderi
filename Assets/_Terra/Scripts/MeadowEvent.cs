using System;

namespace Terra
{
    [Serializable]
    public class StoryEvent
    {
        public string id, region;
        public int number;
        public string title, difficulty, topic;
        public string opening;
        public string speaker, dialogue, situation;
        public Population initial;
        public Intervention[] choices;
    }

    // Only the original meadow simulation uses these numeric balance parameters.
    [Serializable]
    public sealed class MeadowEvent : StoryEvent
    {
        public string completion, intro, lesson;
        public PondChallenge challenge;
        public int rabbitMealsPerBirth;
        public int foxMealsPerBirth;
        public int rabbitFloor;
        public int rabbitLimit;
        public float grassRegrowthSeconds;
        public float starvationSeconds;
        public float foxStarvationSeconds;
        public float foxHungerTimeScale;
    }

    [Serializable]
    public struct Population
    {
        public int grass;
        public int rabbits;
        public int foxes;
        public int kelp, urchins, otters, orcas;
        public int mosquitoes, dragonflies, frogs, reeds;
        // Habitat parameters are percentages, not counts.
        public int flow, bushes, sand, obstruction, hunting, algae;

        public static Population Between(Population a, Population b, float t)
        {
            int Mix(int x, int y) => (int)Math.Round(x + (y - x) * t);
            return new Population {
                grass = Mix(a.grass,b.grass), rabbits = Mix(a.rabbits,b.rabbits), foxes = Mix(a.foxes,b.foxes),
                kelp = Mix(a.kelp,b.kelp), urchins = Mix(a.urchins,b.urchins), otters = Mix(a.otters,b.otters),
                orcas = Mix(a.orcas,b.orcas), mosquitoes = Mix(a.mosquitoes,b.mosquitoes),
                dragonflies = Mix(a.dragonflies,b.dragonflies), frogs = Mix(a.frogs,b.frogs),
                reeds = Mix(a.reeds,b.reeds), flow = Mix(a.flow,b.flow), bushes = Mix(a.bushes,b.bushes),
                sand = Mix(a.sand,b.sand), obstruction = Mix(a.obstruction,b.obstruction),
                hunting = Mix(a.hunting,b.hunting), algae = Mix(a.algae,b.algae)
            };
        }
    }

    [Serializable]
    public sealed class Intervention
    {
        public string label;
        public bool correct;
        public Population immediate;
        public Population settled;
        public string result;
        public string reflection, button, sceneChange;
    }

    [Serializable]
    public sealed class PondChallenge
    {
        public string title, prompt, criteria;
        public string[] reasons, explanations;
        public int correctReason;

        public bool Solved(int insects, int grass, int reason) =>
            insects == 1 && grass == -1 && reason == correctReason;
    }

    public enum Stage { Title, Explore, Observe, Transition, Result, Lost, Complete }

    public sealed class RegionRun
    {
        public Stage Stage { get; private set; } = Stage.Title;
        public int Lives { get; private set; }
        public StoryEvent Current { get; private set; }
        private MeadowEvent Event => Current as MeadowEvent;
        public bool DynamicMeadow => Event != null;
        private System.Collections.Generic.IReadOnlyList<StoryEvent> route;
        private int index, maxLives;
        public int Index => index;
        public Population Population { get; private set; }
        public Intervention Choice { get; private set; }
        private int grassMeals, foxMeals;
        private float regrowthTime, hungerTime;
        public int StarvationDeaths { get; private set; }
        public int FoxStarvationDeaths { get; private set; }
        internal bool Listening { get; set; }
        internal bool ReadingOpening { get; set; }
        public bool Simulating => !ReadingOpening && !Listening && DynamicMeadow && (Stage == Stage.Explore || Stage == Stage.Transition);
        public bool RestoringFoxes => DynamicMeadow && Stage == Stage.Transition && Choice.correct &&
                                     Population.foxes > Event.initial.foxes;
        public float TransitionSeconds => RestoringFoxes ? 7f : Choice?.correct==true ? 4.8f : 3.5f;
        // Waiting at the observation point must not solve the lesson on its own.
        private bool CanLoseRabbit => Simulating &&
            Population.rabbits > (RestoringFoxes ? Choice.settled.rabbits : Event.rabbitFloor);
        public bool CanHunt => CanLoseRabbit && Population.foxes > 0;

        // The lone fox is protected. Start the restored group's clocks together
        // and compress the long interval represented by the time-lapse.
        public float FoxHungerDelta(float seconds) =>
            RestoringFoxes && seconds > 0 ? seconds * Event.foxHungerTimeScale : 0;

        public bool TryStarveFox(float timeWithoutFood)
        {
            if (!RestoringFoxes || Event.foxStarvationSeconds <= 0 ||
                timeWithoutFood < Event.foxStarvationSeconds ||
                Population.foxes <= Choice.immediate.foxes) return false;
            Population current = Population;
            current.foxes--;
            Population = current;
            FoxStarvationDeaths++;
            return true;
        }

        internal enum Meal { None, Orca, Otter, FrogDragonfly, FrogMosquito, Dragonfly }

        // Keep the shortage or abundance described by the current lesson visible.
        internal bool CanFeed(Meal hunter)
        {
            if (Stage != Stage.Explore) return false;
            var p = Population;
            var start = Current.initial;
            switch (hunter)
            {
                case Meal.Orca: return p.hunting > 0 && p.orcas > 0 && p.otters > 1;
                case Meal.Otter: return p.otters > 0 && p.urchins > Math.Max(1, start.urchins*3/4);
                case Meal.FrogDragonfly: return p.frogs > 0 && p.dragonflies > 1;
                case Meal.FrogMosquito:
                case Meal.Dragonfly:
                    return (hunter == Meal.Dragonfly ? p.dragonflies : p.frogs) > 0 &&
                        p.mosquitoes > Math.Max(1, start.mosquitoes*2/3);
                default: return false;
            }
        }

        internal void Feed(Meal hunter)
        {
            if (!CanFeed(hunter)) return;
            var p = Population;
            if (hunter == Meal.Orca) p.otters--;
            else if (hunter == Meal.Otter) p.urchins--;
            else if (hunter == Meal.FrogDragonfly) p.dragonflies--;
            else p.mosquitoes--;
            Population = p;
        }

        public bool TryGraze(int capacity)
        {
            if (!Simulating || Population.grass <= 0 || Population.rabbits <= 0) return false;
            Population current = Population;
            current.grass--;
            // After the last tuft is eaten, the meadow needs a full recovery interval.
            if (current.grass == 0) regrowthTime = 0;
            if (++grassMeals >= Event.rabbitMealsPerBirth)
            {
                grassMeals = 0;
                if (current.rabbits >= 2 && current.rabbits < Math.Min(Event.rabbitLimit, capacity))
                    current.rabbits++;
            }
            Population = current;
            return true;
        }

        public bool TryRegrow(float seconds)
        {
            if (!DynamicMeadow || Stage != Stage.Explore || Population.grass >= Event.initial.grass) return false;
            regrowthTime += seconds;
            if (regrowthTime < Event.grassRegrowthSeconds) return false;
            regrowthTime = 0;
            hungerTime = 0;
            Population current = Population;
            current.grass++;
            Population = current;
            return true;
        }

        public bool FinishFoxMeal(int capacity)
        {
            // Only meals from the restored group qualify. A lone fox cannot breed.
            if (!RestoringFoxes || Population.foxes < 2 ||
                Population.foxes >= Math.Min(capacity, Choice.settled.foxes)) return false;
            if (++foxMeals < Event.foxMealsPerBirth) return false;
            foxMeals = 0;
            Population current = Population;
            current.foxes++;
            Population = current;
            return true;
        }

        public bool TryStarveRabbit(float seconds)
        {
            if (!Simulating || seconds <= 0) return false;
            if (Population.grass > 0 || !CanLoseRabbit || Event.starvationSeconds <= 0)
            {
                hungerTime = 0;
                return false;
            }
            hungerTime += seconds;
            if (hungerTime < Event.starvationSeconds) return false;
            hungerTime = 0;
            StarvationDeaths++;
            LoseRabbit();
            return true;
        }

        public bool TryCatchRabbit()
        {
            if (!CanHunt) return false;
            LoseRabbit();
            return true;
        }

        private void LoseRabbit()
        {
            Population current = Population;
            current.rabbits--;
            Population = current;
        }

        public void StartRegion(MeadowEvent firstEvent, int startingLives)
        {
            StartRoute(new[] { firstEvent }, 0, startingLives);
        }

        public void StartRoute(System.Collections.Generic.IReadOnlyList<StoryEvent> events, int start, int lives)
        {
            route = events;
            index = start;
            maxLives = Math.Max(1, lives);
            RestartRegion();
        }

        // Enter the same final task without fabricating a correct choice for earlier events.
        public void StartPond(System.Collections.Generic.IReadOnlyList<StoryEvent> events, int lives)
        {
            StartRoute(events,events.Count-1,lives);
            index=events.Count-1;
            Current=events[index];
            Stage=Stage.Complete;
        }

        public void RestartRegion()
        {
            while (index > 0 && route[index - 1].region == route[index].region) index--;
            Current = route[index];
            Lives = maxLives;
            ResetEvent();
        }

        public void Observe()
        {
            if (Stage == Stage.Explore)
                Stage = Stage.Observe;
        }

        public void Select(int index)
        {
            if (Stage != Stage.Observe || index < 0 || index >= Current.choices.Length)
                return;

            Choice = Current.choices[index];
            Stage = Stage.Transition;
            if (!Choice.correct)
                Lives--;

            if (!DynamicMeadow)
            {
                Population = Choice.immediate;
                return;
            }
            // Apply only the rabbits added or removed by this intervention.
            Population next = Choice.immediate;
            next.rabbits = Math.Min(Event.rabbitLimit,
                Math.Max(0, Population.rabbits + next.rabbits - Event.initial.rabbits));
            if (next.grass == Event.initial.grass) next.grass = Population.grass;
            if (next.grass > 0) hungerTime = 0;
            foxMeals = 0;
            Population = next;
        }

        public void Project(float progress)
        {
            if (Stage == Stage.Transition && !DynamicMeadow)
                Population = Population.Between(Choice.immediate, Choice.settled, Math.Clamp(progress,0f,1f));
        }

        public void Settle()
        {
            if (Stage != Stage.Transition)
                return;

            if (!DynamicMeadow)
            {
                Population = Choice.settled;
                Stage = Lives == 0 ? Stage.Lost : Stage.Result;
                return;
            }
            // A projected population decline includes the foxes' actual catches.
            Population settled = Choice.settled;
            settled.foxes = Population.foxes;
            if (RestoringFoxes)
                settled.rabbits = Math.Min(settled.rabbits, Population.rabbits);
            else
            {
                settled.rabbits = Population.rabbits;
                settled.grass = Math.Min(settled.grass, Population.grass);
            }
            Population = settled;
            Stage = Lives == 0 ? Stage.Lost : Stage.Result;
        }

        public void Retry()
        {
            if (Stage == Stage.Result && !Choice.correct)
                ResetEvent();
        }

        public void Continue()
        {
            if (Stage != Stage.Result || !Choice.correct) return;
            if (index + 1 == route.Count)
            {
                Stage = Stage.Complete;
                return;
            }
            var next = route[++index];
            if (next.region != Current.region) Lives = maxLives;
            Current = next;
            ResetEvent();
        }

        private void ResetEvent()
        {
            ReadingOpening = false;
            Choice = null;
            grassMeals = foxMeals = 0;
            regrowthTime = hungerTime = 0;
            StarvationDeaths = FoxStarvationDeaths = 0;
            Population = Current.initial;
            Stage = Stage.Explore;
        }
    }
}
