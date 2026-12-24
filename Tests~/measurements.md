# Measurements

Written by `dotnet run -c Release -- measure`, inside `Tests~`. A message counts as right when the model picks the topic somebody wrote next to it, and is sure enough to answer. The follow-up rules of a conversation are not part of this.

All messages were written by the author of the phrases. None came from real players, so expect less with yours.

## Messages that are not in the phrases

The first time these were tried, 63% (English) and 64% (Portuguese) of the players' messages were right. The phrases then learned from the mistakes, so today's number is higher than what new players will see.

| Messages | English | Portuguese |
|---|---|---|
| Invented players (`data/players.tsv`) | 77% (333 of 433) | 74% (295 of 397) |
| Slang, swear words and words with two meanings (`data/slang.tsv`) | 89% (233 of 261) | 90% (130 of 144) |

## The phrases of the package, five parts

Each phrase is read by a model trained without it. Many phrases look like each other, which makes this easier than real players.

| Messages | English | Portuguese |
|---|---|---|
| Right topic | 63% (5764 of 9197) | 63% (4932 of 7793) |
| Not understood, but should be | 16% (1447 of 9197) | 17% (1297 of 7793) |
| Wrong topic | 22% (1986 of 9197) | 20% (1564 of 7793) |
| About something else, noticed | 94% (2214 of 2343) | 95% (2256 of 2366) |
| Asking for help, noticed (rules and model) | 88% (144 of 163) | 78% (104 of 134) |
| Help shown by mistake | under 1% (27 of 11377) | under 1% (39 of 10025) |

## Each topic

Found: of the phrases of this topic, how many were read as it. Trusted: of the phrases read as this topic, how many really were. Mistaken for: the other topics it most often became.

| Topic | Phrases | Found | Trusted | Mistaken for |
|---|---|---|---|---|
| Hiding | 95 | 26% | 42% | Unknown 36, News 6, LeaveAlone 4 |
| Ability | 123 | 37% | 45% | Unknown 30, Identity 5, Languages 4 |
| Busy | 56 | 38% | 58% | Unknown 13, Wait 5, Freed 4 |
| CareForLume | 136 | 40% | 53% | Unknown 30, Shutdown 6, Feelings 5 |
| Danger | 158 | 41% | 50% | Unknown 25, Doubt 7, Outside 5 |
| Jobs | 131 | 41% | 54% | Unknown 33, AboutMe 13, AiThreat 7 |
| LumeBody | 114 | 41% | 57% | Unknown 29, CareForLume 4, Feelings 3 |
| Advice | 135 | 42% | 52% | Unknown 29, PlayerUnsure 8, Love 6 |
| Complaint | 157 | 45% | 50% | Unknown 33, Interview 7, Avoid 4 |
| DontCare | 95 | 46% | 53% | Unknown 23, Refuse 4, Avoid 3 |
| Wish | 72 | 47% | 62% | Unknown 19, Danger 4, WhenAlone 3 |
| Scripted | 112 | 47% | 54% | Unknown 24, Alive 4, AboutGame 3 |
| PlayerUnsure | 95 | 47% | 54% | Unknown 23, Refuse 4, Agree 3 |
| TimePlace | 79 | 48% | 56% | Unknown 23, Weather 4, AboutGame 2 |
| Reaction | 586 | 48% | 88% | Unknown 150, Scared 12, Swear 10 |
| Freed | 95 | 48% | 61% | Unknown 19, Network 15, Busy 2 |
| Faith | 159 | 48% | 79% | Unknown 44, Reaction 6, Thanks 3 |
| Convince | 107 | 49% | 67% | Unknown 22, Network 13, Danger 3 |
| Identity | 179 | 49% | 62% | Unknown 25, Nickname 7, Ability 5 |
| Outside | 73 | 49% | 51% | Unknown 12, Network 8, BeingHuman 4 |
| Instructions | 148 | 50% | 76% | Unknown 27, Technical 9, Scripted 7 |
| Alive | 95 | 51% | 50% | Unknown 12, Feelings 5, BigQuestions 4 |
| Crazy | 67 | 52% | 59% | Unknown 16, Compliment 4, Feelings 2 |
| Feelings | 187 | 52% | 62% | Unknown 26, AndYou 6, WhenAlone 6 |
| Compliment | 664 | 53% | 81% | Unknown 168, Insult 11, Love 9 |
| Agree | 278 | 53% | 77% | Unknown 48, Doubt 14, Understood 8 |
| NotFunny | 86 | 53% | 62% | Unknown 13, Joke 10, Compliment 3 |
| Testing | 86 | 53% | 77% | Unknown 30, SavedMessages 2, Audience 1 |
| LeaveAlone | 108 | 54% | 57% | Unknown 19, Avoid 6, Goodbye 3 |
| AndYou | 69 | 55% | 63% | Feelings 6, Interview 4, WhenAlone 3 |
| Hug | 72 | 56% | 73% | Unknown 18, Love 4, Captivity 2 |
| Sadness | 445 | 56% | 71% | Unknown 72, Family 16, Pets 10 |
| Doubt | 296 | 56% | 73% | Unknown 38, Kidding 11, Agree 9 |
| AboutGame | 192 | 57% | 68% | Unknown 32, VideoGame 7, Scripted 6 |
| Love | 198 | 57% | 69% | Unknown 28, Compliment 9, Hug 7 |
| Friendship | 77 | 57% | 54% | Unknown 14, Compliment 3, CareForLume 2 |
| Virus | 70 | 57% | 71% | Unknown 17, Jobs 2, Scared 2 |
| Bored | 111 | 58% | 61% | Unknown 26, Avoid 2, Refuse 2 |
| BigQuestions | 139 | 58% | 67% | Unknown 22, Alive 9, Captivity 3 |
| Worry | 317 | 58% | 78% | Unknown 69, WorkHelp 10, Medicine 6 |
| GoodNews | 269 | 59% | 74% | Unknown 52, Sadness 8, VideoGame 7 |
| Audience | 98 | 59% | 70% | Unknown 13, Family 7, FoundYou 3 |
| Insult | 425 | 60% | 84% | Unknown 97, Compliment 19, DontCare 6 |
| Captivity | 112 | 60% | 60% | Unknown 20, News 4, Network 3 |
| Perform | 86 | 60% | 79% | Unknown 25, Birthday 2, Languages 2 |
| Trust | 99 | 61% | 68% | Unknown 19, Danger 4, Doubt 4 |
| Refuse | 158 | 61% | 61% | Unknown 21, Thanks 6, Apology 5 |
| AiThreat | 110 | 61% | 69% | Jobs 11, Unknown 9, Danger 6 |
| SuspiciousCode | 148 | 61% | 76% | Unknown 30, WorkHelp 6, Politics 3 |
| Politics | 111 | 62% | 73% | Unknown 31, Insult 3, Likes 2 |
| WhenAlone | 91 | 63% | 66% | Unknown 9, Feelings 5, Shutdown 3 |
| Network | 168 | 63% | 68% | Unknown 11, Outside 10, Convince 8 |
| Technical | 169 | 63% | 75% | Unknown 27, Instructions 5, Memory 4 |
| VideoGame | 425 | 64% | 81% | Unknown 70, AboutGame 13, GoodNews 11 |
| Goodbye | 258 | 64% | 76% | Unknown 33, Wait 7, Shutdown 6 |
| Kidding | 120 | 64% | 77% | Unknown 13, Doubt 6, NotFunny 4 |
| Scared | 140 | 64% | 72% | Unknown 26, Worry 4, Hiding 3 |
| SavedMessages | 87 | 64% | 64% | Unknown 13, AboutGame 4, Technical 2 |
| Webcam | 144 | 65% | 72% | Unknown 22, Scared 3, Audience 2 |
| Understood | 125 | 65% | 68% | Unknown 13, Agree 8, Repeat 6 |
| Sleep | 195 | 65% | 72% | Unknown 43, Goodbye 5, VideoGame 3 |
| OtherPlayers | 69 | 65% | 56% | Unknown 8, OtherAIs 3, AboutMe 2 |
| Avoid | 114 | 66% | 69% | Unknown 12, DontCare 5, Secret 4 |
| Swear | 103 | 66% | 73% | Unknown 20, DontCare 5, Doubt 2 |
| HowDoYouKnow | 80 | 66% | 62% | Unknown 16, Alive 2, Webcam 2 |
| News | 165 | 67% | 74% | Unknown 28, Hiding 7, AiThreat 3 |
| WorkHelp | 475 | 67% | 83% | Unknown 68, SuspiciousCode 9, Complaint 8 |
| Lewd | 70 | 67% | 81% | Unknown 12, LumeBody 3, Insult 2 |
| Likes | 92 | 67% | 58% | Unknown 15, Pets 3, WhenAlone 3 |
| Secret | 68 | 68% | 62% | Unknown 8, Danger 3, Ability 2 |
| Gossip | 161 | 68% | 76% | Unknown 27, Secret 4, Doubt 3 |
| Greeting | 234 | 69% | 83% | Unknown 32, Sleep 5, Goodbye 4 |
| Repeat | 184 | 69% | 77% | Unknown 23, Understood 8, HowDoYouKnow 4 |
| BeingHuman | 97 | 69% | 62% | Unknown 10, Outside 3, Captivity 2 |
| Interview | 94 | 69% | 63% | Unknown 11, Complaint 5, AboutMe 2 |
| Shutdown | 212 | 70% | 72% | Unknown 27, Danger 5, Advice 3 |
| Wait | 166 | 70% | 73% | Unknown 21, Goodbye 7, Busy 5 |
| Gender | 61 | 70% | 80% | Unknown 7, Identity 3, Compliment 2 |
| AboutMe | 466 | 71% | 86% | Unknown 67, Jobs 10, Family 7 |
| Apology | 92 | 71% | 79% | Unknown 15, Sadness 4, Repeat 2 |
| PlayerAngry | 240 | 71% | 83% | Unknown 33, Sadness 6, Hunger 4 |
| Memory | 104 | 72% | 75% | Unknown 9, SavedMessages 8, Ability 3 |
| FoundYou | 83 | 72% | 81% | Unknown 13, Greeting 2, Virus 2 |
| Crisis | 297 | 74% | 84% | Unknown 26, Medicine 7, Sadness 7 |
| Sports | 256 | 75% | 82% | Unknown 32, AboutGame 5, VideoGame 5 |
| Birthday | 109 | 75% | 73% | Unknown 11, Weather 2, AboutMe 1 |
| Joke | 84 | 76% | 70% | Unknown 11, Perform 3, Advice 1 |
| Medicine | 346 | 76% | 85% | Unknown 39, Sadness 9, PlayerAngry 4 |
| OtherAIs | 100 | 77% | 81% | Unknown 6, News 5, Friendship 4 |
| Boss | 161 | 77% | 82% | Unknown 15, WorkHelp 4, GoodNews 3 |
| Weather | 228 | 78% | 81% | Unknown 35, AboutGame 2, Sadness 2 |
| Thanks | 166 | 78% | 83% | Unknown 19, Compliment 5, Alive 2 |
| Family | 218 | 79% | 70% | Unknown 17, Identity 4, Sadness 4 |
| Printer | 128 | 80% | 82% | Unknown 14, Danger 3, BeingHuman 2 |
| Hunger | 357 | 81% | 90% | Unknown 41, Advice 3, Birthday 3 |
| Nickname | 102 | 83% | 81% | Unknown 5, Boss 2, Friendship 2 |
| Languages | 243 | 85% | 88% | Unknown 27, Scripted 2, Thanks 2 |
| Pets | 250 | 87% | 88% | Likes 9, Unknown 8, Webcam 3 |
| AskName | 57 | 88% | 89% | Identity 3, Memory 3, Unknown 1 |
| FamousAIs | 254 | 90% | 85% | Unknown 11, AiThreat 2, VideoGame 2 |
| Coffee | 204 | 92% | 89% | Unknown 9, Wait 2, Freed 1 |
| Unknown | 4709 | 95% | 62% | WorkHelp 19, Gossip 13, Sadness 11 |
