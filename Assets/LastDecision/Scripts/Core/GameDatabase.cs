using System.Collections.Generic;
using UnityEngine;

namespace LastDecision.Core
{
    public sealed class GameDatabase : MonoBehaviour
    {
        public static GameDatabase Instance { get; private set; }
        private readonly Dictionary<string, DecisionEvent> events = new();

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildEvents();
        }

        public DecisionEvent Get(string id) =>
            events.TryGetValue(id, out var value) ? value : null;

        private void Add(string id, string title, string situation, string location, params DecisionOption[] options)
        {
            events[id] = new DecisionEvent {
                id = id, title = title, situation = situation, location = location, options = options
            };
        }

        private void BuildEvents()
        {
            Add("morning", "The Envelope",
                "A sealed envelope is waiting on your desk. It contains a cash offer from a local business owner who wants a problem solved quietly.",
                "Office",
                new DecisionOption {id="take", title="Take the deal", description="Easy money, but someone may remember what you did.", money=500, reputation=-8, influence=5, stress=12, energy=-10, nextEventId="client"},
                new DecisionOption {id="refuse", title="Refuse", description="Keep your hands clean and walk away.", reputation=4, influence=-2, stress=-4, energy=-2, nextEventId="client"},
                new DecisionOption {id="inspect", title="Inspect the envelope", description="Look for clues before deciding.", influence=2, stress=4, energy=-5, nextEventId="client"}
            );

            Add("client", "A Difficult Client",
                "Your first client of the day asks you to choose between protecting a colleague and exposing a mistake that could cost the company a contract.",
                "Office",
                new DecisionOption {id="protect", title="Protect the colleague", description="You absorb part of the blame.", reputation=3, influence=6, stress=10, nextEventId="street"},
                new DecisionOption {id="expose", title="Tell the truth", description="The facts are clear, even if the consequences hurt.", reputation=8, influence=-4, stress=8, nextEventId="street"},
                new DecisionOption {id="delay", title="Delay the decision", description="Buy yourself time.", stress=-5, energy=-8, nextEventId="street"}
            );

            Add("street", "The Stranger",
                "On your way home, a stranger recognizes you and asks for help. You have only enough time for one last decision today.",
                "Street",
                new DecisionOption {id="help", title="Help", description="Spend your remaining energy helping someone you don't know.", reputation=6, influence=4, stress=-3, energy=-20, nextEventId="endday"},
                new DecisionOption {id="ignore", title="Keep walking", description="You need to protect your own future.", money=100, stress=3, energy=0, nextEventId="endday"},
                new DecisionOption {id="question", title="Ask questions first", description="Find out what is really happening.", influence=5, stress=2, energy=-8, nextEventId="endday"}
            );

            Add("endday", "The Day Ends",
                "The city goes quiet. Your choices today will affect tomorrow, even if you don't see the consequences yet.",
                "Apartment",
                new DecisionOption {id="sleep", title="Sleep", description="Recover and prepare for tomorrow.", energy=30, stress=-12, nextEventId="morning"},
                new DecisionOption {id="reflect", title="Reflect", description="Think through what your decisions changed.", reputation=1, influence=2, energy=15, stress=-5, nextEventId="morning"}
            );
        }
    }
}
