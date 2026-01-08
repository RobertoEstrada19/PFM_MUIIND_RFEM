# Code_Integration_VS

Sistema de visión artificial 3D desarrollado en C# y HALCON para la detección, 
identificación y estimación de la pose espacial de piezas de fundición a partir
de nubes de puntos capturadas mediante un escáner 3D industrial MotionCam 3D de Photoneo.

El sistema está diseñado para operar en entornos no deterministas, donde las 
piezas presentan posiciones y orientaciones aleatorias, y genera información geométrica 
precisa orientada a su futura integración en procesos industriales de automatización y 
robotización, como el desmazarotaje.

Este proyecto forma parte del Proyecto Fin de Máster en Ingeniería Industrial y 
representa la transición desde un sistema previamente validado en entorno simulado 
hacia una implementación experimental con datos reales adquiridos mediante un sensor 
3D industrial.

---

## Descripción general del sistema

El sistema implementa un flujo completo de procesamiento 3D que permite:

- Adquirir nubes de puntos desde un sensor 3D industrial
- Transformar la escena a un sistema de coordenadas de referencia previamente calibrado
- Preprocesar la nube de puntos (filtrado de suelo y validación de escena)
- Realizar registro geométrico 3D basado en modelos de superficie
- Detectar piezas base y piezas con periféricos (mazarota)
- Extraer información de pose y volumen de las piezas (bounding box)
- Gestión y actualización de estructuras de datos que representan el estado geométrico y temporal de los objetos detectados a lo largo de iteraciones consecutivas.


El sistema trabaja de forma iterativa, procesando escenas consecutivas y
actualizando la información de los objetos detectados en cada ciclo.

---

## Flujo de funcionamiento

1. Carga de modelos 3D de referencia (STL)
2. Creación de modelos de superficie 3D
3. Configuración del sensor 3D
4. Adquisición de la nube de puntos de la escena
5. Transformación de la escena al sistema de coordenadas calibrado
6. Filtrado geométrico de la nube (eliminación de suelo)
7. Registro 3D de piezas base y piezas con periféricos
8. Extracción de poses y bounding boxes
9. Identificación de piezas con o sin periféricos
10. Asignación y actualización de parámetros e identificadores de objeto

---

## Estructura del proyecto

- `Program.cs`  
  Contiene el flujo principal del sistema: adquisición de datos, procesamiento
  3D, registro geométrico, identificación de objetos y gestión del ciclo iterativo.

- `ID_Objeto.cs`  
  Define la estructura de datos asociada a cada objeto detectado, incluyendo
  información geométrica, pose, estado, tiempo de captura y seguimiento temporal.

---

## Requisitos previos

Para ejecutar el sistema es necesario:

- Sensor 3D industrial correctamente conectado
- Sensor previamente calibrado en un sistema de coordenadas conocido
- Configuración válida del dispositivo y del usuario (UserSet)
- Entorno HALCON correctamente instalado y licenciado
- SDK del sensor 3D instalado y operativo (PhoXi Control)
- Visual Studio con soporte para C#

Las librerías propietarias no se incluyen en este repositorio por motivos de licencia.
No obstante, el código permite analizar la arquitectura del sistema, el flujo de
procesamiento y la lógica de integración entre adquisición, procesamiento 3D y
gestión del estado de los objetos.


---

## Uso del sistema

1. Conectar el sensor 3D al sistema
2. Verificar que el sensor está calibrado y configurado
3. Abrir la solución en Visual Studio
4. Ejecutar el programa
5. Iniciar la adquisición (modo continuo)
6. El sistema procesa automáticamente cada escena capturada

La información de los objetos detectados se muestra por consola, incluyendo:
- Identificador del objeto
- Presencia o ausencia de periféricos (mazarota)
- Componentes de traslación y rotación de la pose estimada

---

## Dependencias externas
Este proyecto requiere software y librerías propietarias no incluidas en el repositorio:

- HALCON (HalconDotNet, HDevEngine), necesario para el procesamiento de visión artificial y el registro geométrico 3D.
- PhoXi Control, requerido para la configuración, inicialización y operación del sensor 3D industrial.


El código se proporciona con fines académicos y de documentación técnica.
No se garantiza su compilación directa sin la correcta configuración del entorno.

---

## Estado del proyecto

El sistema implementa un prototipo funcional de visión artificial 3D orientado
a la validación del enfoque, la arquitectura software y el flujo de procesamiento.
No está concebido como un producto final industrial.

---

## Autor

Roberto Estrada  
_Máster Universitario en Ingeniería Industrial (MUIIND) de la Universidad de Deusto_
