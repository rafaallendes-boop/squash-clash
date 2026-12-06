# Medición (no es regresión): ¿tapa la tarjeta con la línea «Ver repetición» a los cuerpos?

Copia temporal (borrada, no versionada) de `ZCompactResultCardTests` con la línea del botón forzada a verse (46 u + márgenes) en un partido de Demo, para medir con los mismos criterios (b1–b3, c) de la spec de la tarjeta compacta. Corrida única, bajo el lock. 52 tests: 32 pasan, 20 fallan. **Esto no es una puerta de la PR 5**: es una medición para el informe; la regresión existente (sin botón, partido de Demo) no cambia.

| Prueba | Resultado |
|---|---|
| BothBodies_AreClearOfTheCard(SE-375x667,Fondista) | Failed SE-375x667 Fondista (b3) longest + four records human body (x:205.00, y:420.60, width:33.54, height:53.65) crosses the card (x:17.13, y:454.95, width:393.88, height:298.55)   Expected: False   But was |
| BothBodies_AreClearOfTheCard(SE-375x667,Definidor) | Failed SE-375x667 Definidor (b3) longest + four records human body (x:211.34, y:420.61, width:27.81, height:53.64) crosses the card (x:17.13, y:454.95, width:393.88, height:298.55)   Expected: False   But wa |
| BothBodies_AreClearOfTheCard(SE-375x667,Completo) | Failed SE-375x667 Completo (b3) longest + four records human body (x:204.99, y:420.63, width:33.54, height:53.62) crosses the card (x:17.13, y:454.95, width:393.88, height:298.55)   Expected: False   But was |
| BothBodies_AreClearOfTheCard(Mini-375x812,Fondista) | Failed Mini-375x812 Fondista (b2) longest + one record line rival body (x:156.66, y:471.49, width:43.70, height:66.83) crosses the card (x:15.60, y:536.49, width:358.70, height:263.74)   Expected: False   Bu |
| BothBodies_AreClearOfTheCard(Mini-375x812,Definidor) | Failed Mini-375x812 Definidor (b3) longest + four records human body (x:184.89, y:466.30, width:37.19, height:59.48) crosses the card (x:15.60, y:505.30, width:358.70, height:294.93)   Expected: False   But  |
| BothBodies_AreClearOfTheCard(Mini-375x812,Completo) | Failed Mini-375x812 Completo (b3) longest + four records human body (x:184.89, y:466.31, width:37.19, height:59.48) crosses the card (x:15.60, y:505.30, width:358.70, height:294.93)   Expected: False   But w |
| BothBodies_AreClearOfTheCard(Pro-402x874,Fondista) | Failed Pro-402x874 Fondista (b3) longest + four records human body (x:193.85, y:467.20, width:33.42, height:59.65) crosses the card (x:15.49, y:513.31, width:358.13, height:291.66)   Expected: False   But wa |
| BothBodies_AreClearOfTheCard(Pro-402x874,Definidor) | Failed Pro-402x874 Definidor (b3) longest + four records human body (x:184.48, y:467.25, width:37.26, height:59.60) crosses the card (x:15.49, y:513.31, width:358.13, height:291.66)   Expected: False   But w |
| BothBodies_AreClearOfTheCard(Pro-402x874,Completo) | Failed Pro-402x874 Completo (b3) longest + four records human body (x:193.82, y:466.87, width:33.44, height:59.98) crosses the card (x:15.49, y:513.31, width:358.13, height:291.66)   Expected: False   But wa |
| BothBodies_AreClearOfTheCard(ProMax-430x932,Fondista) | Failed ProMax-430x932 Fondista (b3) longest + four records human body (x:191.84, y:466.59, width:30.80, height:59.45) crosses the card (x:15.71, y:511.74, width:358.28, height:293.94)   Expected: False   But |
| BothBodies_AreClearOfTheCard(ProMax-430x932,Definidor) | Failed ProMax-430x932 Definidor (b3) longest + four records human body (x:194.21, y:466.06, width:33.35, height:59.98) crosses the card (x:15.71, y:511.74, width:358.28, height:293.94)   Expected: False   Bu |
| BothBodies_AreClearOfTheCard(ProMax-430x932,Completo) | Failed ProMax-430x932 Completo (b3) longest + four records human body (x:191.83, y:466.53, width:30.85, height:59.51) crosses the card (x:15.71, y:511.74, width:358.28, height:293.94)   Expected: False   But |
| BothBodies_AreClearOfTheCard_InDev(SE-375x667,Fondista) | Failed SE-375x667 Fondista dev (b2) human body (x:213.43, y:420.56, width:30.09, height:53.69) crosses the card (x:17.13, y:455.53, width:393.88, height:267.72)   Expected: False   But was:  True |
| BothBodies_AreClearOfTheCard_InDev(SE-375x667,Definidor) | Failed SE-375x667 Definidor dev (b2) human body (x:205.00, y:420.60, width:33.55, height:53.65) crosses the card (x:17.13, y:455.53, width:393.88, height:267.72)   Expected: False   But was:  True |
| BothBodies_AreClearOfTheCard_InDev(SE-375x667,Completo) | Failed SE-375x667 Completo dev (b2) human body (x:205.00, y:420.60, width:33.55, height:53.65) crosses the card (x:17.13, y:455.53, width:393.88, height:267.72)   Expected: False   But was:  True |
| BothBodies_AreClearOfTheCard_InDev(Mini-375x812,Fondista) | Failed Mini-375x812 Fondista dev (b2) rival body (x:160.93, y:477.46, width:32.18, height:60.86) crosses the card (x:15.60, y:536.49, width:358.70, height:263.74)   Expected: False   But was:  True |
| BothBodies_AreClearOfTheCard_InDev(Mini-375x812,Definidor) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(Mini-375x812,Completo) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(Pro-402x874,Fondista) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(Pro-402x874,Definidor) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(Pro-402x874,Completo) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(ProMax-430x932,Fondista) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(ProMax-430x932,Definidor) | Passed  |
| BothBodies_AreClearOfTheCard_InDev(ProMax-430x932,Completo) | Passed  |
| WorstCase_LeavesTorsoHeadAndRacketClear(SE-375x667) | Failed SE-375x667 human Torso (x:220.89, y:429.93, width:14.65, height:27.94) is under the card (x:17.13, y:454.95, width:393.88, height:298.55)   Expected: False   But was:  True |
| WorstCase_LeavesTorsoHeadAndRacketClear(Mini-375x812) | Failed Mini-375x812 human Torso (x:202.51, y:476.54, width:16.25, height:31.12) is under the card (x:15.60, y:489.70, width:358.70, height:310.53)   Expected: False   But was:  True |
| WorstCase_LeavesTorsoHeadAndRacketClear(Pro-402x874) | Failed Pro-402x874 human Torso (x:200.22, y:477.62, width:16.13, height:31.02) is under the card (x:15.49, y:498.15, width:358.13, height:306.83)   Expected: False   But was:  True |
| WorstCase_LeavesTorsoHeadAndRacketClear(ProMax-430x932) | Failed ProMax-430x932 human Torso (x:200.68, y:476.89, width:15.90, height:30.93) is under the card (x:15.71, y:496.34, width:358.28, height:309.34)   Expected: False   But was:  True |
