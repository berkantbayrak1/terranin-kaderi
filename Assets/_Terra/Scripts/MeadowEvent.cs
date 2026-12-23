using System;

namespace Terra
{
    [Serializable]
    public sealed class MeadowEvent
    {
        public string region;
        public string title;
        public string dialogue;
        public string situation;
        public string completion, intro, lesson;
        public PondChallenge challenge;
        public Population initial;
        public Intervention[] choices;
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
    }

    [Serializable]
    public sealed class Intervention
    {
        public string label;
        public bool correct;
        public Population immediate;
        public Population settled;
        public string result;
        public string reflection, hint;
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
        public MeadowEvent Event { get; private set; }
        public Population Population { get; private set; }
        public Intervention Choice { get; private set; }
        private int grassMeals, foxMeals;
        private float regrowthTime, hungerTime;
        public int StarvationDeaths { get; private set; }
        public int FoxStarvationDeaths { get; private set; }
        public bool Simulating => Stage == Stage.Explore || Stage == Stage.Transition;
        public bool RestoringFoxes => Stage == Stage.Transition && Choice.correct &&
                                     Population.foxes > Event.initial.foxes;
        public float TransitionSeconds => RestoringFoxes ? 7f : 3.5f;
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
            if (Stage != Stage.Explore || Population.grass >= Event.initial.grass) return false;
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
            Event = firstEvent;
            Lives = Math.Max(1, startingLives);
            ResetEvent();
        }

        public void Observe()
        {
            if (Stage == Stage.Explore)
                Stage = Stage.Observe;
        }

        public void Select(int index)
        {
            if (Stage != Stage.Observe || index < 0 || index >= Event.choices.Length)
                return;

            Choice = Event.choices[index];
            Stage = Stage.Transition;
            if (!Choice.correct)
                Lives--;

            // Apply only the rabbits added or removed by this intervention.
            Population next = Choice.immediate;
            next.rabbits = Math.Min(Event.rabbitLimit,
                Math.Max(0, Population.rabbits + next.rabbits - Event.initial.rabbits));
            if (next.grass == Event.initial.grass) next.grass = Population.grass;
            if (next.grass > 0) hungerTime = 0;
            foxMeals = 0;
            Population = next;
        }

        public void Settle()
        {
            if (Stage != Stage.Transition)
                return;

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
            if (Stage == Stage.Result && Choice.correct)
                Stage = Stage.Complete;
        }

        private void ResetEvent()
        {
            Choice = null;
            grassMeals = foxMeals = 0;
            regrowthTime = hungerTime = 0;
            StarvationDeaths = FoxStarvationDeaths = 0;
            Population = Event.initial;
            Stage = Stage.Explore;
        }
    }
}