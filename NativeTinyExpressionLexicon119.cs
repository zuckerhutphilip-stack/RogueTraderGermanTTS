using System;
using System.Collections.Generic;
namespace RogueTraderGermanTTS
{
    // German interpretations of the labels shipped with TinyTTS. Empty cues are
    // deliberately not used for automatic inference.
    internal static class NativeTinyExpressionLexicon119
    {
        internal sealed class Entry
        {
            internal readonly string Name, Meaning, Cue;
            internal Entry(string[] row) { Name=row[0]; Meaning=row[1]; Cue=row[2]; }
        }
        internal static readonly Dictionary<string,Entry> Entries=Load();
        private static Dictionary<string,Entry> Load()
        {
            var result=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
            foreach(string line in Data.Split('\n'))
            {
                if(string.IsNullOrWhiteSpace(line))continue;
                string[] row=line.TrimEnd('\r').Split(';');
                if(row.Length!=3)throw new InvalidOperationException("Ungültiger Ausdruckseintrag");
                result.Add(row[0],new Entry(row));
            }
            return result;
        }
        internal static string Describe(string name) =>
            Entries.TryGetValue(name,out var entry)?entry.Meaning:name;
        private const string Data=@"abhorrence;Abscheu;voller\s+Abscheu
absorption;Versunkenheit;versunken\w*
acerbity;Schärfe im Ton;beißend\w*
ache;Schmerz;schmerzerfüllt\w*
acidity;Gereiztheit;gereizt\w*
acrimony;Bitterkeit im Ton;verbittert\w*
adoration;Anbetung;anbetend\w*
affection;Zuneigung;liebevoll\w*
agony;Todesqual;qualvoll\w*|voller\s+Qual
alarm;Alarmiertheit;alarmiert\w*
alleviation;Linderung;gelindert\w*
altered perception;Veränderte Wahrnehmung;
amazement;Staunen;erstaunt\w*
amusement;Belustigung;belustigt\w*|amüsiert\w*
anger;Wut;wütend\w*
anguish;Seelische Qual;gequält\w*
annoyance;Genervtheit;genervt\w*
anticipation;Erwartung;erwartungsvoll\w*
anxiety;Besorgnis und Angst;besorgt\w*
apathy;Teilnahmslosigkeit;teilnahmslos\w*
appreciation;Wertschätzung;wertschätzend\w*
apprehension;Banges Erwarten;bang\w*
astonishment;Erstaunen;erstaunt\w*
astonishment/surprise;Erstaunen und Überraschung;überrascht\w*
attention;Aufmerksamkeit;aufmerksam\w*
awe;Ehrfürchtiges Staunen;ehrfürchtig\w*
awestruck;Ehrfürchtig erschüttert;ehrfürchtig\w*
awkwardness;Unbeholfenheit;verlegen\w*
bantering;Neckisches Geplänkel;neckisch\w*
beatitude;Selige Ruhe;selig\w*
being drunk;Betrunkenheit;betrunken\w*
bewilderment;Ratlosigkeit;ratlos\w*
bitterness;Bitterkeit;bitter\w*
bliss;Glückseligkeit;glückselig\w*
boredom;Langeweile;gelangweilt\w*
brooding;Düsteres Grübeln;grüblerisch\w*
burnout;Erschöpfung durch Überlastung;ausgebrannt\w*
butterflies in the stomach;Aufgeregte Vorfreude;kribbelig\w*
calmness;Ruhe;gelassen\w*
caring;Fürsorglichkeit;fürsorglich\w*
carnal desire;Körperliches Verlangen;begehrlich\w*
chagrin;Beschämte Enttäuschung;gekränkt\w*
cheerfulness;Heiterkeit;heiter\w*
clemency;Gnade;gnädig\w*
comfort;Trost und Geborgenheit;getröstet\w*|geborgen\w*
compassion;Mitgefühl;mitfühlend\w*
concentration;Konzentration;konzentriert\w*
concern;Besorgnis;besorgt\w*
confusion;Verwirrung;verwirrt\w*
contemplation;Nachsinnen;nachdenklich\w*
contempt;Verachtung;verächtlich\w*
contentment;Zufriedenheit;zufrieden\w*
contrition;Reue;reumütig\w*
courage;Mut;mutig\w*
covetousness;Habgier;habgierig\w*
craving;Drängendes Verlangen;sehnsüchtig\w*
curiosity;Neugier;neugierig\w*
cynicism;Zynismus;zynisch\w*
deep focus;Tiefe Konzentration;hochkonzentriert\w*
dejection;Niedergeschlagenheit;niedergeschlagen\w*
delight;Entzücken;entzückt\w*
desire;Verlangen;verlangend\w*
desire to harm;Schädigungswunsch;
despair;Verzweiflung;verzweifelt\w*
desperation;Verzweifelte Dringlichkeit;verzweifelt\w*
detachment;Distanz;distanziert\w*
determination;Entschlossenheit;entschlossen\w*
detestation;Abscheu;voller\s+Abscheu
devotion;Hingabe;hingebungsvoll\w*
dignity;Würde;würdevoll\w*
disappointment;Enttäuschung;enttäuscht\w*
disapproval;Missbilligung;missbilligend\w*
discomfiture;Verlegenheit;beschämt\w*
disdain;Geringschätzung;geringschätzig\w*
disgust;Ekel;angeekelt\w*
dismay;Bestürzung;bestürzt\w*
disorientation;Orientierungslosigkeit;orientierungslos\w*
distress;Seelische Not;verängstigt\w*
distrust;Misstrauen;misstrauisch\w*
doubt;Zweifel;zweifelnd\w*
dread;Bange Furcht;bangend\w*
ease;Ungezwungenheit;ungezwungen\w*
ecstasy;Ekstase;ekstatisch\w*
elation;Hochstimmung;hocherfreut\w*
embarrassment;Peinliche Verlegenheit;verlegen\w*
emotional blunting;Emotionale Abgestumpftheit;abgestumpft\w*
emotional numbness;Emotionale Taubheit;innerlich\s+taub
encouragement;Ermutigung;ermutigend\w*
engrossment;Vertiefung;vertieft\w*
enragement;Empörung;entrüstet\w*
enthusiasm;Begeisterung;begeistert\w*
envy;Neid;neidisch\w*
exasperation;Verärgerte Ungeduld;entnervt\w*
excitement;Aufregung;aufgeregt\w*
exhaustion;Erschöpfung;erschöpft\w*
exhilaration;Beschwingtheit;beschwingt\w*
existential void;Existenzielle Leere;innerlich\s+leer
fascination;Faszination;fasziniert\w*
fatigue;Ermüdung;ermüdet\w*
fatigue/exhaustion;Müdigkeit und Erschöpfung;ermattet\w*
fear;Angst;ängstlich\w*
feeling horny;Sexuelle Erregung;
feeling turned on;Sexuelle Erregung;
fervor;Eifer;eifrig\w*
flabbergasted;Fassungsloses Staunen;fassungslos\w*
fondness;Zuneigung;liebevoll\w*
foreboding;Vorahnung;ahnend\w*
forgiveness;Vergebung;verzeihend\w*
fulfillment;Erfüllung;erfüllt\w*
fury;Heftiger Zorn;zornig\w*
gladness;Frohsein;froh\w*
gratefulness;Dankbarkeit;dankbar\w*
gratitude;Dankbarkeit;dankbar\w*
grief;Trauer über Verlust;trauernd\w*
guilt;Schuldgefühl;schuldbewusst\w*
happiness;Glück;glücklich\w*
hate;Hass;hasserfüllt\w*
having a crush;Schwärmerei;verliebt\w*
heartache;Herzeleid;herzgebrochen\w*
helplessness;Hilflosigkeit;hilflos\w*
homesickness;Heimweh;heimwehkrank\w*
honor;Ehre;geehrt\w*
hope;Hoffnung;hoffnungsvoll\w*
hope/optimism;Hoffnung und Zuversicht;zuversichtlich\w*
horror;Entsetzen;entsetzt\w*
humiliation;Demütigung;gedemütigt\w*
impatience;Ungeduld;ungeduldig\w*
impatience and irritability;Ungeduld und Reizbarkeit;unwillig\w*
indifference;Gleichgültigkeit;gleichgültig\w*
infatuation;Verliebte Verblendung;verknallt\w*
insensitivity;Gefühllosigkeit;gefühllos\w*
inspiration;Inspiration;inspiriert\w*
interest;Interesse;interessiert\w*
intoxication;Rausch;berauscht\w*
intoxication/altered states;Rauschzustand;benommen\w*
intrigue;Neugierige Faszination;neugierig\w*
irascibility;Jähzorn;jähzornig\w*
irritability;Reizbarkeit;reizbar\w*
irritation;Ärger;verärgert\w*
jealousy;Eifersucht;eifersüchtig\w*
jealousy & envy;Eifersucht und Neid;neidisch\w*
jesting;Scherzen;scherzend\w*
joviality;Leutseligkeit;leutselig\w*
joy;Freude;freudig\w*
jubilation;Jubelndes Glück;jubelnd\w*
laughter;Lachen;lachend\w*
letdown;Enttäuschung;enttäuscht\w*
lethargy;Antriebslosigkeit;antriebslos\w*
liberation;Befreiung;befreit\w*
lighthearted fun;Unbeschwerte Freude;unbeschwert\w*
lightness;Leichtigkeit;leichtfüßig\w*
loathing;Ekel und Abscheu;voller\s+Abscheu
longing;Sehnsucht;sehnsüchtig\w*
lust;Lust;lüstern\w*
malevolence;Böswilligkeit;böswillig\w*
malevolence/malice;Böswilligkeit und Bosheit;boshaft\w*
malice;Bosheit;boshaft\w*
meditation;Meditative Versenkung;meditativ\w*
melancholy;Melancholie;melancholisch\w*
mirth;Heiterkeit;vergnügt\w*
misery;Elend;elend\w*
mocking playfully;Spielerischer Spott;neckisch\w*
mortification;Tiefe Beschämung;beschämt\w*
mournfulness;Trauer;trauernd\w*
nervousness;Nervosität;nervös\w*
nostalgia;Nostalgie;nostalgisch\w*
numbness;Taubheit;innerlich\s+taub
optimism;Optimismus;optimistisch\w*
pain;Schmerz;schmerzerfüllt\w*
panic;Panik;panisch\w*
peacefulness;Friedliche Ruhe;friedvoll\w*
peevishness;Mürrische Gereiztheit;mürrisch\w*
pensiveness;Nachdenklichkeit;nachdenklich\w*
perplexity;Ratlosigkeit;ratlos\w*
pessimism;Pessimismus;pessimistisch\w*
physical pain;Körperlicher Schmerz;schmerzgekrümmt\w*
pining;Schmerzliche Sehnsucht;sehnsüchtig\w*
playfulness;Verspieltheit;verspielt\w*
pleasure;Vergnügen;vergnügt\w*
pleasure/ecstasy;Vergnügen und Ekstase;ekstatisch\w*
pondering;Grübeln;grübelnd\w*
powerlessness;Ohnmacht;ohnmächtig\w*
pride;Stolz;stolz\w*
provoking lightly;Leichtes Provozieren;provozierend\w*
rage;Raserei;rasend\s+vor\s+Wut
rancor;Groll;voller\s+Groll
rapture;Entzückung;entzückt\w*
reflection;Nachdenken;nachdenklich\w*
regret;Bedauern;bedauernd\w*
relaxation;Entspannung;entspannt\w*
relief;Erleichterung;erleichtert\w*
remorse;Gewissensbisse;reumütig\w*
repulsion;Abstoßung;angewidert\w*
resentment;Groll;verbittert\w*
respite;Atempause;
restlessness;Unruhe;ruhelos\w*
reverence;Ehrfurcht;ehrfürchtig\w*
revulsion;Abscheu;angeekelt\w*
ribbing;Neckerei;neckisch\w*
romantic desire;Romantisches Verlangen;romantisch\w*
sadism;Sadismus;
sadness;Traurigkeit;traurig\w*
satisfaction;Befriedigung;zufrieden\w*
saudade;Wehmütige Sehnsucht;wehmütig\w*
schadenfreude;Schadenfreude;schadenfroh\w*
scorn;Hohn;höhnisch\w*
self-confidently;Selbstsicherheit;selbstsicher\w*
self-consciousness;Befangenheit;befangen\w*
self-pity;Selbstmitleid;selbstmitleidig\w*
serenity;Heiterer Gleichmut;gelassen\w*
sexual lust;Sexuelle Lust;
shame;Scham;verschämt\w*
sharpness;Schärfe im Ton;schroff\w*
shock;Schock;erschrocken\w*
short-temperedness;Jähzorn;jähzornig\w*
shyness;Schüchternheit;schüchtern\w*
silliness;Albernheit;albern\w*
skepticism;Skepsis;skeptisch\w*
solace;Trost;getröstet\w*
sorrow;Trauer;traurig\w*
sourness;Missmut;mieslaunig\w*
spite;Trotz und Bosheit;trotzig\w*
startlement;Erschrecken;erschrocken\w*
stoicism;Stoische Ruhe;stoisch\w*
stupor;Starrheit;erstarrt\w*
submission;Unterwürfigkeit;unterwürfig\w*
suffering;Leiden;leidend\w*
sullenness;Düsterer Unmut;finster\w*
superiority;Überlegenheit;überlegen\w*
surprise;Überraschung;überrascht\w*
suspicion;Verdacht;argwöhnisch\w*
sympathy;Mitgefühl;mitfühlend\w*
tartness;Bissigkeit;bissig\w*
teasing;Necken;neckend\w*
tenderness;Zärtlichkeit;zärtlich\w*
terror;Schrecken;vor\s+Schrecken\s+zitternd
thankfulness;Dankbarkeit;dankbar\w*
thankfulness/gratitude;Dankbarkeit;dankbar\w*
thoughtfulness;Nachdenkliche Fürsorge;bedachtsam\w*
torment;Qual;gepeinigt\w*
tranquility;Ruhe;ruhig\w*
trepidation;Banges Zögern;zögerlich\w*
triumph;Triumph;triumphierend\w*
trust;Vertrauen;vertrauensvoll\w*
uncertainty;Unsicherheit;unsicher\w*
unease;Unbehagen;unbehaglich\w*
upset;Aufgewühltheit;aufgewühlt\w*
vexation;Verdruss;verdrießlich\w*
warmth;Herzlichkeit;herzlich\w*
weariness;Mattigkeit;matt\w*
wistfulness;Wehmütigkeit;wehmütig\w*
wonder;Staunen;staunend\w*
worry;Sorge;besorgt\w*
wrath;Zorn;zornig\w*
yearning;Sehnsucht;sehnsüchtig\w*
zeal;Eifer;eifrig\w*";
    }
}
