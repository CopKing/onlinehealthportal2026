using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using online_health_portal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace online_health_portal.Controllers
{
    /// <summary>One scored possibility, surfaced to the view.</summary>
    public class SymptomMatch
    {
        public string Condition { get; set; } = "";
        public string Department { get; set; } = "";
        public string Severity { get; set; } = "Routine";   // Emergency | Urgent | Routine
        public string Advice { get; set; } = "";
        public int Percent { get; set; }
        public List<string> Matched { get; set; } = new List<string>();
    }

    public class AiDiagnosticsController : Controller
    {
        private readonly OnlineHealthPortalContext _context;

        public AiDiagnosticsController(OnlineHealthPortalContext context)
        {
            _context = context;
        }

        // ══════════════════════════════════════════════════════════════════
        //  RULE CATALOGUE
        //
        //  Every condition scores independently against the description and the
        //  best evidence wins — unlike an if/else chain, where whichever branch
        //  is written first wins regardless of how weak its match is.
        //
        //  Weights: 3 = specific to this condition, 2 = suggestive, 1 = generic.
        //  "fever" is a 1 nearly everywhere; "coughing up blood" is a 3 in one place.
        // ══════════════════════════════════════════════════════════════════

        private class Rule
        {
            public string Condition = "";
            public string Department = "";
            public string Severity = "Routine";
            public string Advice = "";
            public (string Term, int Weight)[] Terms = Array.Empty<(string, int)>();
        }

        private static readonly Rule[] Catalogue = new[]
        {
            // ───────────────────────── EMERGENCIES ─────────────────────────
            new Rule {
                Condition = "Possible heart attack",
                Department = "Cardiologist", Severity = "Emergency",
                Advice = "Call emergency services now. Sit down, stay still, and do not drive yourself. If you have been prescribed medication for your heart, take it as directed while you wait.",
                Terms = new[] { ("chest pain",3), ("chest pressure",3), ("crushing chest",3), ("heart attack",3),
                                ("pain in my chest",3), ("my chest hurts",3), ("chest hurts",3),
                                ("pressure in my chest",3), ("tight chest",3), ("chest tightness",3), ("tightness in chest",3),
                                ("pain in my left arm",3), ("left arm pain",3), ("arm and jaw",3), ("jaw pain",2),
                                ("cold sweat",2), ("sweating",1), ("shortness of breath",2), ("short of breath",2),
                                ("heart racing",1), ("palpitations",1), ("pain spreading to arm",3) }
            },
            new Rule {
                Condition = "Possible stroke",
                Department = "Neurologist", Severity = "Emergency",
                Advice = "Call emergency services immediately. Note the time symptoms started — treatment depends on it. Do not eat or drink anything.",
                // Emergency rules carry extra phrasings on purpose. Exact-phrase matching
                // misses "face is drooping" if we only store "face drooping", and a missed
                // stroke costs far more than a missed rash.
                Terms = new[] { ("stroke",3), ("face drooping",3), ("face is drooping",3), ("droopy face",3),
                                ("drooping",2), ("slurred speech",3), ("speech is slurred",3), ("slurring",3),
                                ("cannot speak",3), ("can t speak",3), ("cant speak",3), ("trouble speaking",3),
                                ("weakness on one side",3), ("weak on one side",3), ("numb on one side",3),
                                ("numbness on one side",3), ("one side of my body",3), ("one side of my face",3),
                                ("arm went numb",2), ("sudden confusion",2), ("vision loss",2),
                                ("worst headache of my life",3), ("sudden severe headache",3) }
            },
            new Rule {
                Condition = "Possible anaphylaxis",
                Department = "Emergency", Severity = "Emergency",
                Advice = "Call emergency services now. Use an adrenaline auto-injector if you carry one. Lie flat with your legs raised unless breathing is difficult.",
                Terms = new[] { ("anaphylaxis",3), ("throat closing",3), ("throat is closing",3), ("swollen throat",3),
                                ("tongue swelling",3), ("swollen tongue",3), ("lips swelling",3), ("swollen lips",3),
                                ("face swelling",2), ("swollen face",2), ("cannot breathe",3), ("can t breathe",3),
                                ("cant breathe",3), ("hives all over",2), ("hives",2), ("bee sting",2),
                                ("after a bee sting",2), ("allergic reaction",2), ("peanut",2), ("epipen",3) }
            },
            new Rule {
                Condition = "Suspected appendicitis",
                Department = "Emergency", Severity = "Emergency",
                Advice = "Go to an emergency department now for imaging. Do not eat or drink in case surgery is needed, and avoid painkillers that could mask symptoms.",
                Terms = new[] { ("appendix",3), ("appendicitis",3), ("lower right abdomen",3), ("right side of my stomach",3),
                                ("pain moved to my right",3), ("rebound tenderness",3), ("stomach pain",1),
                                ("nausea",1), ("fever",1), ("cannot straighten up",2) }
            },
            new Rule {
                Condition = "Possible meningitis",
                Department = "Emergency", Severity = "Emergency",
                Advice = "Go to an emergency department immediately. A rash that does not fade when pressed with a glass is a red flag — do not wait to see if it improves.",
                Terms = new[] { ("meningitis",3), ("stiff neck",3), ("neck stiffness",3), ("rash that does not fade",3),
                                ("light hurts my eyes",2), ("sensitive to light",2), ("photophobia",2),
                                ("severe headache",2), ("high fever",2), ("confusion",1) }
            },
            new Rule {
                Condition = "Severe breathing difficulty",
                Department = "Pulmonologist", Severity = "Emergency",
                Advice = "Call emergency services. Sit upright, loosen tight clothing, and use a rescue inhaler if you have one.",
                Terms = new[] { ("cannot catch my breath",3), ("can t catch my breath",3), ("gasping",3),
                                ("struggling to breathe",3), ("hard to breathe",3), ("trouble breathing",3),
                                ("difficulty breathing",3), ("lips turning blue",3), ("lips are turning blue",3),
                                ("turning blue",3), ("blue lips",3),
                                ("severe shortness of breath",3), ("cannot breathe",3), ("cant breathe",3),
                                ("choking",2), ("wheezing badly",2) }
            },
            new Rule {
                Condition = "Mental health crisis",
                Department = "Psychiatrist", Severity = "Emergency",
                Advice = "Please reach out right now — call your local crisis line or emergency services, or go to your nearest emergency department. You do not have to handle this alone, and help is available immediately.",
                Terms = new[] { ("suicidal",3), ("suicide",3), ("kill myself",3), ("killing myself",3),
                                ("end my life",3), ("end it all",3), ("want to die",3), ("better off dead",3),
                                ("self harm",3), ("hurt myself",3), ("harm myself",3), ("cutting myself",3),
                                ("no reason to live",3), ("no point living",3), ("overdose",3) }
            },
            new Rule {
                Condition = "Head injury",
                Department = "Emergency", Severity = "Emergency",
                Advice = "Seek emergency care, especially after losing consciousness or if vomiting starts. Do not be left alone for the next 24 hours.",
                Terms = new[] { ("hit my head",3), ("head injury",3), ("concussion",3), ("knocked out",3),
                                ("passed out after",2), ("vomiting after hitting",3), ("blurred vision after",2) }
            },
            new Rule {
                Condition = "Seizure",
                Department = "Neurologist", Severity = "Emergency",
                Advice = "Call emergency services if this is a first seizure, lasted over five minutes, or another follows. Do not restrain the person or put anything in their mouth.",
                Terms = new[] { ("seizure",3), ("fit",2), ("convulsions",3), ("shaking uncontrollably",3),
                                ("epilepsy",2), ("blacked out",2) }
            },
            new Rule {
                Condition = "Severe bleeding",
                Department = "Emergency", Severity = "Emergency",
                Advice = "Apply firm continuous pressure with a clean cloth and call emergency services. Keep the injured part raised if you can.",
                Terms = new[] { ("bleeding heavily",3), ("won t stop bleeding",3), ("blood everywhere",3),
                                ("deep cut",2), ("vomiting blood",3), ("blood in my stool",2), ("coughing up blood",3) }
            },

            // ─────────────────────────── URGENT ────────────────────────────
            new Rule {
                Condition = "Asthma flare-up",
                Department = "Pulmonologist", Severity = "Urgent",
                Advice = "Use your reliever inhaler and sit upright. If it isn't easing within 10 minutes or you need the inhaler again quickly, seek urgent care.",
                Terms = new[] { ("asthma",3), ("inhaler",3), ("wheezing",3), ("chest tight",2),
                                ("short of breath",2), ("breathing",1), ("cough at night",2) }
            },
            new Rule {
                Condition = "Possible pneumonia",
                Department = "Pulmonologist", Severity = "Urgent",
                Advice = "See a doctor within the day. Pneumonia usually needs examination and often a chest X-ray.",
                Terms = new[] { ("pneumonia",3), ("green phlegm",3), ("rusty phlegm",3), ("chest pain when breathing",3),
                                ("productive cough",2), ("high fever",2), ("chills",2), ("cough",1), ("fever",1) }
            },
            new Rule {
                Condition = "Diabetes warning signs",
                Department = "Endocrinologist", Severity = "Urgent",
                Advice = "Arrange a blood glucose test in the next day or two. Persistent thirst with frequent urination and weight loss should not be left.",
                Terms = new[] { ("diabetes",3), ("very thirsty",3), ("always thirsty",3), ("urinating often",3),
                                ("peeing a lot",3), ("blurred vision",2), ("losing weight",2), ("very tired",1),
                                ("wounds not healing",2) }
            },
            new Rule {
                Condition = "Possible kidney stone",
                Department = "Urologist", Severity = "Urgent",
                Advice = "Seek same-day care. The pain is often severe and comes in waves — bring a urine sample if you can.",
                Terms = new[] { ("kidney stone",3), ("flank pain",3), ("pain in my side and back",3),
                                ("blood in urine",3), ("pain comes in waves",2), ("severe back pain",2), ("nausea",1) }
            },
            new Rule {
                Condition = "Urinary tract infection",
                Department = "Urologist", Severity = "Urgent",
                Advice = "See a doctor — UTIs usually need antibiotics. Drink plenty of water meanwhile. Back pain or fever with this needs same-day attention.",
                Terms = new[] { ("uti",3), ("burning when i pee",3), ("burning urination",3), ("painful urination",3),
                                ("urinary tract",3), ("cloudy urine",2), ("need to pee constantly",2), ("smelly urine",2) }
            },
            new Rule {
                Condition = "Possible blood clot (DVT)",
                Department = "Cardiologist", Severity = "Urgent",
                Advice = "Seek urgent medical assessment today. Do not massage or rub the area.",
                Terms = new[] { ("blood clot",3), ("dvt",3), ("swollen calf",3), ("one leg swollen",3),
                                ("leg is red and warm",3), ("calf pain",2), ("after a long flight",2) }
            },
            new Rule {
                Condition = "Eye injury or sudden vision change",
                Department = "Ophthalmologist", Severity = "Urgent",
                Advice = "Get same-day assessment. Do not rub the eye, and avoid contact lenses until you've been seen.",
                Terms = new[] { ("lost vision",3), ("sudden vision",3), ("something in my eye",3), ("eye injury",3),
                                ("flashes of light",3), ("floaters",2), ("curtain over my vision",3), ("double vision",2) }
            },
            new Rule {
                Condition = "Severe dehydration",
                Department = "General Practitioner", Severity = "Urgent",
                Advice = "Sip oral rehydration solution steadily. Seek urgent care if you can't keep fluids down or haven't passed urine in eight hours.",
                Terms = new[] { ("dehydrated",3), ("no urine",3), ("cannot keep fluids down",3), ("very dizzy standing",2),
                                ("dry mouth",2), ("vomiting everything",2), ("sunken eyes",2) }
            },

            // ─────────────────────────── ROUTINE ───────────────────────────
            new Rule {
                Condition = "Common cold",
                Department = "General Practitioner", Severity = "Routine",
                Advice = "Rest, fluids, and time — most colds settle within a week. See a doctor if symptoms worsen after day five or a high fever develops.",
                Terms = new[] { ("runny nose",3), ("blocked nose",3), ("stuffy nose",3), ("sneezing",3),
                                ("common cold",3), ("sore throat",2), ("cough",1), ("headache",1) }
            },
            new Rule {
                Condition = "Influenza",
                Department = "General Practitioner", Severity = "Routine",
                Advice = "Rest and stay hydrated. Flu tends to come on suddenly with body aches. Contact a doctor if breathing becomes difficult or fever passes three days.",
                Terms = new[] { ("flu",3), ("influenza",3), ("body aches",3), ("aching all over",3),
                                ("came on suddenly",2), ("fever",2), ("chills",2), ("exhausted",1), ("cough",1) }
            },
            new Rule {
                Condition = "Gastroenteritis or food poisoning",
                Department = "Gastroenterologist", Severity = "Routine",
                Advice = "Small frequent sips of water or rehydration solution. Ease back to bland food when you can. See a doctor if there's blood, or if it lasts beyond two days.",
                Terms = new[] { ("diarrhea",3), ("diarrhoea",3), ("food poisoning",3), ("vomiting",3),
                                ("threw up",2), ("stomach cramps",2), ("nausea",2), ("stomach",1), ("ate something bad",2) }
            },
            new Rule {
                Condition = "Migraine",
                Department = "Neurologist", Severity = "Routine",
                Advice = "Rest somewhere dark and quiet. Over-the-counter pain relief taken early often helps. Track triggers — a diary is genuinely useful at your appointment.",
                Terms = new[] { ("migraine",3), ("throbbing headache",3), ("one side of my head",3),
                                ("aura",3), ("light makes it worse",3), ("nausea with headache",2),
                                ("headache",1), ("dizzy",1) }
            },
            new Rule {
                Condition = "Tension headache",
                Department = "General Practitioner", Severity = "Routine",
                Advice = "Usually eases with rest, hydration and a break from screens. Frequent headaches are worth discussing with a doctor.",
                Terms = new[] { ("tension headache",3), ("band around my head",3), ("tight head",2),
                                ("neck and shoulder tension",2), ("stress headache",3), ("headache",1) }
            },
            new Rule {
                Condition = "Sinusitis",
                Department = "ENT Specialist", Severity = "Routine",
                Advice = "Steam inhalation and saline rinses help. If it persists beyond ten days or the pain is severe, see a doctor.",
                Terms = new[] { ("sinus",3), ("sinusitis",3), ("face pain",2), ("pressure behind my eyes",3),
                                ("blocked nose",2), ("post nasal drip",3), ("headache",1) }
            },
            new Rule {
                Condition = "Sore throat or tonsillitis",
                Department = "ENT Specialist", Severity = "Routine",
                Advice = "Warm fluids and rest. See a doctor if swallowing is very difficult, or there's white patches with a high fever — that may need antibiotics.",
                Terms = new[] { ("sore throat",3), ("tonsils",3), ("tonsillitis",3), ("painful swallowing",3),
                                ("white spots on my throat",3), ("swollen glands",2), ("hoarse",2) }
            },
            new Rule {
                Condition = "Ear infection",
                Department = "ENT Specialist", Severity = "Routine",
                Advice = "See a doctor if there's discharge, hearing loss, or pain lasting beyond two days. Do not put cotton buds in the ear.",
                Terms = new[] { ("ear pain",3), ("earache",3), ("ear infection",3), ("ear discharge",3),
                                ("muffled hearing",2), ("ringing in my ears",2), ("blocked ear",2) }
            },
            new Rule {
                Condition = "Allergic rhinitis (hay fever)",
                Department = "Allergist", Severity = "Routine",
                Advice = "An antihistamine usually helps. Note what sets it off — pollen, dust or animals — as that guides treatment.",
                Terms = new[] { ("hay fever",3), ("itchy eyes",3), ("watery eyes",3), ("sneezing",2),
                                ("pollen",3), ("dust",2), ("allergy",2), ("runny nose",1) }
            },
            new Rule {
                Condition = "Dermatitis or eczema",
                Department = "Dermatologist", Severity = "Routine",
                Advice = "Keep the area moisturised and avoid known irritants. See a doctor if it spreads, weeps, or doesn't settle within a fortnight.",
                Terms = new[] { ("eczema",3), ("dermatitis",3), ("itchy rash",3), ("dry patches",3),
                                ("scaly skin",3), ("rash",2), ("itchy",1), ("red skin",2) }
            },
            new Rule {
                Condition = "Acne",
                Department = "Dermatologist", Severity = "Routine",
                Advice = "Gentle cleansing twice daily and avoid picking. A dermatologist can help if it's persistent or scarring.",
                Terms = new[] { ("acne",3), ("pimples",3), ("spots on my face",3), ("blackheads",3), ("breakout",2), ("oily skin",2) }
            },
            new Rule {
                Condition = "Fungal skin infection",
                Department = "Dermatologist", Severity = "Routine",
                Advice = "Keep the area clean and dry. Antifungal creams are usually effective — see a doctor if it spreads or returns.",
                Terms = new[] { ("ringworm",3), ("athlete s foot",3), ("fungal",3), ("jock itch",3),
                                ("circular rash",3), ("peeling between my toes",3), ("itchy",1) }
            },
            new Rule {
                Condition = "Acid reflux (GERD)",
                Department = "Gastroenterologist", Severity = "Routine",
                Advice = "Smaller meals, and avoid lying down for three hours after eating. Persistent reflux should be reviewed — it shouldn't just be lived with.",
                Terms = new[] { ("heartburn",3), ("acid reflux",3), ("gerd",3), ("burning in my chest after eating",3),
                                ("sour taste",3), ("indigestion",2), ("burping",1) }
            },
            new Rule {
                Condition = "Constipation",
                Department = "Gastroenterologist", Severity = "Routine",
                Advice = "More fibre, more water, and regular movement. See a doctor if there's blood, or a lasting change in bowel habit.",
                Terms = new[] { ("constipated",3), ("constipation",3), ("cannot poop",3), ("hard stools",3),
                                ("straining",2), ("bloated",1), ("no bowel movement",3) }
            },
            new Rule {
                Condition = "Lower back pain",
                Department = "Orthopedic", Severity = "Routine",
                Advice = "Keep gently moving rather than resting completely. Seek urgent care if there's numbness in the groin or loss of bladder control.",
                Terms = new[] { ("back pain",3), ("lower back",3), ("sciatica",3), ("pain down my leg",3),
                                ("slipped disc",3), ("hurt my back lifting",3), ("stiff back",2) }
            },
            new Rule {
                Condition = "Arthritis or joint inflammation",
                Department = "Orthopedic", Severity = "Routine",
                Advice = "Low-impact movement helps more than rest. A doctor can confirm the type — treatment differs a lot between them.",
                Terms = new[] { ("arthritis",3), ("joint pain",3), ("knee pain",3), ("stiff joints",3),
                                ("swollen joints",3), ("worse in the morning",2), ("hip pain",2), ("joint",1) }
            },
            new Rule {
                Condition = "Sprain or strain",
                Department = "Orthopedic", Severity = "Routine",
                Advice = "Rest, ice, compression and elevation for the first 48 hours. If you can't bear weight at all, get it X-rayed.",
                Terms = new[] { ("sprained",3), ("twisted my ankle",3), ("pulled a muscle",3), ("strain",2),
                                ("swollen ankle",3), ("bruised",2), ("injured playing",2) }
            },
            new Rule {
                Condition = "Anxiety",
                Department = "Psychiatrist", Severity = "Routine",
                Advice = "Slow breathing helps in the moment — in for four, out for six. Anxiety responds well to talking therapy, and asking for that is a reasonable first step.",
                Terms = new[] { ("anxiety",3), ("anxious",3), ("panic attack",3), ("racing thoughts",3),
                                ("worrying constantly",3), ("on edge",2), ("cannot relax",2), ("heart racing",1) }
            },
            new Rule {
                Condition = "Low mood or depression",
                Department = "Psychiatrist", Severity = "Routine",
                Advice = "This is common and treatable, and talking to someone is a real step rather than a last resort. A doctor can go through the options with you.",
                Terms = new[] { ("depressed",3), ("depression",3), ("no motivation",3), ("hopeless",3),
                                ("nothing feels good",3), ("sad all the time",3), ("cannot get out of bed",2),
                                ("tired",1), ("sad",1) }
            },
            new Rule {
                Condition = "Insomnia",
                Department = "General Practitioner", Severity = "Routine",
                Advice = "Keep a consistent wake time and get screens out of the bedroom. If it's lasted over a month, it's worth a conversation with a doctor.",
                Terms = new[] { ("insomnia",3), ("cannot sleep",3), ("trouble sleeping",3), ("waking up at night",3),
                                ("lying awake",3), ("tired but wired",2), ("no sleep",2) }
            },
            new Rule {
                Condition = "Conjunctivitis",
                Department = "Ophthalmologist", Severity = "Routine",
                Advice = "Wash hands often — it spreads easily. See a doctor if vision is affected or it doesn't clear within a week.",
                Terms = new[] { ("pink eye",3), ("conjunctivitis",3), ("red eye",3), ("eye discharge",3),
                                ("crusty eyes",3), ("itchy eyes",2), ("gritty eyes",2) }
            },
            new Rule {
                Condition = "Dental problem",
                Department = "Dentist", Severity = "Routine",
                Advice = "See a dentist rather than a doctor. Facial swelling with a toothache needs same-day attention.",
                Terms = new[] { ("toothache",3), ("tooth pain",3), ("gums bleeding",3), ("swollen gum",3),
                                ("wisdom tooth",3), ("sensitive teeth",2), ("cavity",2) }
            },
            new Rule {
                Condition = "Vertigo",
                Department = "ENT Specialist", Severity = "Routine",
                Advice = "Move slowly when changing position and avoid driving while symptomatic. Worth reviewing if it recurs.",
                Terms = new[] { ("vertigo",3), ("room is spinning",3), ("spinning",3), ("off balance",2),
                                ("dizzy when i move my head",3), ("dizzy",1) }
            },
            new Rule {
                Condition = "High blood pressure",
                Department = "Cardiologist", Severity = "Routine",
                Advice = "Get a proper reading taken. Hypertension rarely causes symptoms, which is exactly why it's worth checking.",
                Terms = new[] { ("blood pressure",3), ("hypertension",3), ("bp is high",3), ("pounding headache",2), ("nosebleeds",2) }
            },
            new Rule {
                Condition = "Anaemia",
                Department = "General Practitioner", Severity = "Routine",
                Advice = "A blood test will confirm it. Fatigue with paleness and breathlessness on stairs is a common pattern.",
                Terms = new[] { ("anaemia",3), ("anemia",3), ("pale",3), ("always tired",2), ("breathless on stairs",3),
                                ("brittle nails",2), ("heavy periods",2), ("tired",1) }
            },
            new Rule {
                Condition = "Thyroid problem",
                Department = "Endocrinologist", Severity = "Routine",
                Advice = "A blood test will settle it. Unexplained weight change with temperature sensitivity is the usual reason to check.",
                Terms = new[] { ("thyroid",3), ("neck swelling",3), ("always cold",2), ("always hot",2),
                                ("weight gain",2), ("weight loss",2), ("hair falling out",2) }
            },
            new Rule {
                Condition = "Menstrual or gynaecological concern",
                Department = "Gynecologist", Severity = "Routine",
                Advice = "Track your cycle and symptoms before the appointment — it makes the consultation far more useful.",
                Terms = new[] { ("period pain",3), ("heavy periods",3), ("missed period",3), ("cramps",2),
                                ("menstrual",3), ("irregular periods",3), ("pms",2) }
            }
        };

        // Words that raise urgency regardless of which condition matched
        private static readonly string[] SeverityFlags =
        {
            "severe", "unbearable", "excruciating", "worst", "sudden", "suddenly",
            "getting worse", "cannot move", "cannot stand", "collapsed", "fainted"
        };

        // ══════════════════════════════════════════════════════════════════
        //  MATCHING
        // ══════════════════════════════════════════════════════════════════

        /// Lower-case, strip punctuation, pad with spaces. Padding lets us test for
        /// " cold " rather than "cold", so "cold" no longer fires inside "colder".
        private static string Normalize(string s)
        {
            var sb = new StringBuilder(" ");
            foreach (var ch in s.ToLowerInvariant())
            {
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            sb.Append(' ');
            return Regex.Replace(sb.ToString(), @"\s+", " ");
        }

        private static bool Has(string haystack, string term)
        {
            return haystack.Contains(" " + term + " ");
        }

        private static List<SymptomMatch> Score(string description)
        {
            var text = Normalize(description);
            var results = new List<SymptomMatch>();

            bool severe = SeverityFlags.Any(f => Has(text, f));

            foreach (var rule in Catalogue)
            {
                var hits = rule.Terms.Where(t => Has(text, t.Term)).ToList();
                if (hits.Count == 0) continue;

                var score = hits.Sum(h => h.Weight);

                // Benchmark against what a clear-cut description of this condition
                // would score, so the percentage reflects evidence rather than a constant.
                var benchmark = rule.Terms.OrderByDescending(t => t.Weight).Take(3).Sum(t => t.Weight);
                var pct = (int)Math.Round(100.0 * Math.Min(score, benchmark) / Math.Max(benchmark, 1));

                var severity = rule.Severity;
                if (severe && severity == "Routine") severity = "Urgent";

                results.Add(new SymptomMatch
                {
                    Condition = rule.Condition,
                    Department = rule.Department,
                    Severity = severity,
                    Advice = rule.Advice,
                    Percent = Math.Clamp(pct, 20, 95),
                    Matched = hits.Select(h => h.Term).ToList()
                });
            }

            // An emergency always outranks a better-scoring routine match — a strong
            // "common cold" reading must never bury a weak "possible stroke" one.
            int Rank(string s) => s == "Emergency" ? 2 : s == "Urgent" ? 1 : 0;

            return results
                .OrderByDescending(r => Rank(r.Severity))
                .ThenByDescending(r => r.Percent)
                .ThenByDescending(r => r.Matched.Count)
                .ToList();
        }

        // ══════════════════════════════════════════════════════════════════
        //  ACTIONS
        // ══════════════════════════════════════════════════════════════════

        private async Task<int?> CurrentPatientIdAsync()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return null;

            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId.Value);
            return patient?.PatientId;
        }

        public IActionResult CheckSymptoms()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CheckSymptoms(string symptoms)
        {
            if (string.IsNullOrWhiteSpace(symptoms))
            {
                ViewBag.Error = "Please describe what you're experiencing.";
                return View();
            }

            var matches = Score(symptoms);

            string condition, advice, department, severity;
            decimal percent;

            if (matches.Count == 0)
            {
                // Saying "General Consultation, 60%" on a description we understood
                // nothing from invents a result. Better to admit it and ask for more.
                condition = "Not enough to go on";
                advice = "We couldn't match your description to a known pattern. Try adding how long it's been going on, where exactly it hurts, and anything that makes it better or worse. If you're worried, book a general consultation.";
                department = "General Practitioner";
                severity = "Routine";
                percent = 0M;
            }
            else
            {
                var top = matches[0];
                condition = top.Condition;
                advice = top.Advice;
                department = top.Department;
                severity = top.Severity;
                percent = top.Percent;

                ViewBag.Alternatives = matches.Skip(1).Take(3).ToList();
                ViewBag.Matched = top.Matched;
            }

            var diagnosis = new AiDiagnostic
            {
                PatientId = await CurrentPatientIdAsync(),
                SymptomText = symptoms,
                PredictedCondition = condition,
                Recommendation = advice,
                ConfidenceScore = percent,
                CreatedAt = DateTime.Now
            };

            _context.Add(diagnosis);
            await _context.SaveChangesAsync();

            ViewBag.Result = diagnosis;
            ViewBag.Severity = severity;
            ViewBag.Department = department;

            return View();
        }

        // Past checks — scoped to the signed-in user.
        public async Task<IActionResult> History()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Account");

            var role = HttpContext.Session.GetString("UserRole");

            if (role == "ADMIN")
            {
                var all = await _context.AiDiagnostics
                    .Include(d => d.Patient)
                    .OrderByDescending(d => d.CreatedAt)
                    .ToListAsync();

                return View(all);
            }

            var patientId = await CurrentPatientIdAsync();
            if (patientId == null)
            {
                return View(new List<AiDiagnostic>());
            }

            var mine = await _context.AiDiagnostics
                .Where(d => d.PatientId == patientId.Value)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return View(mine);
        }
    }
}
