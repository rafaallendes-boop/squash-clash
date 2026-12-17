# Tutorial guiado y enlaces de Ajustes

Rafa reportó en iPhone 16 Pro con la build 1.0 (2125) que el golpe guiado acababa en «Tarde» y aparecía «No pudimos preparar la pelota». Autorizó el uso de Codex sobre el límite semanal para esta corrección. Base `663d58f1`, que incorpora #251. Autoría y comprobación de Codex, revisión propia.

## Reproducción y causa

La prueba PlayMode abre el tutorial, apunta, carga y suelta con eventos de `Touchscreen`. Modela el orden de Unity cuando el toque relanza la pelota antes de `BallSimulationHost.Update`. El primer cuadro informa ocho pasos de delta, aunque su observación llega solo 2 ms después del nuevo lanzamiento. Sobre la base, el golpe queda `Failed/after-k-out` y el tutorial emite `guided-error` por esa misma causa. Los dos casos de Ajustes en ES y EN también fallan por la URL visible. RED de aserción en `d7e067b3`, 2/5 aprobadas, 3 fallidas. El intento anterior compiló una aserción que esta versión de NUnit no ofrece y quedó separado de la evidencia del RED.

`Launch` reinicia el reloj de la pelota con la hora del lanzamiento. En ese mismo cuadro, el delta completo que lee `Update` incluye tiempo anterior al lanzamiento. La pelota avanza esos pasos mientras el tiempo observado apenas avanza. Cuando llega la orden sintética, el mapa ya ubica la suelta después del último paso legal. El tutorial usa la operación existente que descarta el delta del cuadro al pasar de la vista detenida al relanzamiento en directo. La orden sigue entrando por el contrato existente, con la mira y la potencia del dedo. CA-5 conserva las rutas protegidas y los radios.

## Ajustes y comprobación

Los botones «Privacidad» y «Soporte» siguen abriendo las páginas localizadas. En Ajustes se quitaron las URL, el correo y el aviso «Abriendo en Safari…» asociado a estos botones. La versión técnica continúa visible. Créditos conserva sus detalles.

GREEN filtrado 31/31, incluido el golpe que aplica `Perfect` en el paso previsto con la mira y la potencia elegidas, y la apertura de enlaces de Ajustes y Créditos en ES y EN. Los resultados de las cuatro puertas se publican en el PR. XML, logs y suma de la evidencia RED en `Logs/tutorial-fix-evidence/` del worktree. La reproducción corresponde a PlayMode en el Mac. La confirmación física queda pendiente para una build con el arreglo.
