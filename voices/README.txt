SOUND PACKS: your own recorded callouts

Make a folder in here, e.g. voices\MyPack\, put one audio file per line in it, then type MyPack
under Sound pack folder on the editor's Voice page (Edit layout.bat, Voice...).
Files are .mp3 by default (packExt in config.js can be wav or ogg). Any file you leave out is
spoken by the chosen voice instead, so a pack can be as small as you like.
Only use recordings you made yourself or have the right to use.

File name      What it is for (standard wording)
shields.mp3    Shields failing, <face>
hull50.mp3     Hull at fifty percent
hull25.mp3     Hull critical
missile.mp3    Missile, missile
h2.mp3         Hydrogen low
qtfuel.mp3     Quantum fuel low
qtready.mp3    Quantum ready
arrive.mp3     Arriving, <dest>
qtdone.mp3     Quantum travel complete
o2_5.mp3       Oxygen, five minutes
o2_2.mp3       Oxygen, two minutes
o2_1.mp3       Oxygen, one minute
rad3.mp3       Radiation warning
rad7.mp3       Radiation danger, leave the area
armIn.mp3      Entering armistice zone
armOut.mp3     Leaving armistice zone
crime.mp3      Crime stat <n>
objective.mp3  Objective complete
contract.mp3   Contract complete
preflight.mp3  Pre-flight complete
glow.mp3       <label> low
ghigh.mp3      <label> high

Lines with <face>, <dest>, <n> or <label> are spoken with the real value by the voice;
a recorded file for them plays as it is (e.g. arrive.mp3 could just say "Arriving").
