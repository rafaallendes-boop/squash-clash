# GREEN — botón «Ver repetición» y capa (Repetición PR 5), 6 dic 2026

Mismos tests del RED, bajo el lock, scripts oficiales sin modificar.

- EditMode `UserMetricsReplayTests`: **4/4** (`editmode-UserMetricsReplay-green.xml`).
- PlayMode `ZReplayButtonTests`: **30/30**, 0 errores CS (`playmode-ZReplayButton-green.xml`).

Primera corrida de GREEN: 8/30 (`playmode-ZReplayButton-green1-8of30.xml`), por dos cosas **mías**, no por el producto:
1. Mi arnés no hacía avanzar el balanceo de las figuras (`CharacterView.Animate`, `SwingView.Tick`) entre pasos de simulación, así que `figure.Swinging` seguía verdadero y el saludo de raquetas no empezaba nunca. Se corrigió el arnés (igual que `ZReplayRecorderTests.SimStep`); ningún test cambió de aserción.
2. El botón «Ver repetición» medía 44 u en el CSS y la aserción de «dedo» (≥ 44 u, la de `ZCompactResultCardTests`) lo midió en 43,80–43,95 u en el SE, Pro y ProMax (la unidad del panel no es exacta). Se subió a 46 u como los demás botones de la tarjeta. No se tocó ninguna tolerancia.
