namespace CleanCom.Domain.Legal;

/// <summary>
/// The drafts published as version 1 the first time the API starts, while the legal area writes the final texts. What
/// CleanCom must fill in is in brackets ([RAZÓN SOCIAL]). The office publishes the final text as a new version in
/// Operación › Documentos legales, asking the invitados to accept it again.
/// </summary>
public static class LegalDefaults
{
    public static IReadOnlyList<LegalDocument> Drafts() =>
    [
        new() { Type = LegalDocumentType.AvisoPrivacidad, Version = 1, Title = "Aviso de privacidad", Body = AvisoPrivacidad },
        new() { Type = LegalDocumentType.TerminosCondiciones, Version = 1, Title = "Términos y condiciones", Body = TerminosCondiciones },
    ];

    public const string AvisoPrivacidad = """
        # Aviso de privacidad integral

        BORRADOR: este texto está en revisión por el área legal. Lo que va entre corchetes falta por llenar.

        Última actualización: [FECHA].

        ## Quién es el responsable de tus datos

        [RAZÓN SOCIAL] ("CleanCom"), con domicilio en [DOMICILIO COMPLETO], es responsable del uso y protección de tus datos personales, de acuerdo con la Ley Federal de Protección de Datos Personales en Posesión de los Particulares.

        ## Qué datos recabamos

        - Identificación y contacto: nombre, celular con WhatsApp, otro teléfono y correo electrónico.
        - Domicilio: las direcciones donde recogemos y entregamos tus prendas, sus referencias y, si nos la das, su ubicación en el mapa.
        - Del servicio: tus pedidos, prendas, tickets, montos, forma de pago, promociones y cupones, fotos que toma el chofer como evidencia de la recolección y la entrega, y el registro de las llamadas y mensajes que tenemos contigo.
        - De la app: tu PIN (lo guardamos cifrado, nadie puede leerlo), el identificador de tu teléfono para mandarte notificaciones y, solo cuando tocas "Usar mi ubicación", la ubicación de tu teléfono en ese momento.

        No recabamos datos personales sensibles.

        ## Para qué usamos tus datos

        Finalidades necesarias para darte el servicio:

        - Agendar, recoger, lavar, planchar y entregar tus prendas.
        - Mandarte avisos del servicio por WhatsApp, SMS o notificación: tu código de acceso, la confirmación de tu cita, cuando el chofer va en camino y cuando tu pedido está listo.
        - Mostrarte en el mapa dónde va tu chofer.
        - Cobrar, [FACTURAR,] atender aclaraciones, quejas y reclamos.
        - Proteger tu cuenta y evitar fraudes.

        Finalidades secundarias, que no son necesarias para el servicio:

        - Mandarte promociones, cupones y novedades.
        - Pedirte tu opinión sobre el servicio.
        - Hacer estadísticas para mejorar el servicio.

        Si no quieres que usemos tus datos para las finalidades secundarias, apaga las promociones en la app (Mi cuenta › Mis datos) o escríbenos a [CORREO DE PRIVACIDAD]. Negarte no afecta el servicio.

        ## Con quién compartimos tus datos

        No vendemos tus datos. Para darte el servicio los tratan, por cuenta de CleanCom y solo para eso, estos proveedores:

        - Meta (WhatsApp) y Twilio (SMS), para mandarte mensajes y tu código de acceso.
        - Apple, Google y Expo, para las notificaciones de la app.
        - Los servicios de mapas (Google Maps, Apple Maps y OpenStreetMap), para ubicar tu dirección y mostrar el recorrido del chofer.
        - [PROVEEDOR DEL SERVIDOR], donde se guarda la información.
        - [SISTEMA DE PUNTO DE VENTA], para tus tickets.

        Solo compartimos tus datos con otros cuando la ley lo exige, por ejemplo a una autoridad que lo pida conforme a derecho.

        ## Tus derechos

        Puedes acceder a tus datos, corregirlos, pedir que los cancelemos u oponerte a su uso (derechos ARCO), y también revocar tu consentimiento o limitar su uso. Para hacerlo escribe a [CORREO DE PRIVACIDAD] o llama al [TELÉFONO], con:

        - Tu nombre y el celular con el que usas CleanCom.
        - Un correo o medio para responderte.
        - Una copia de tu identificación oficial (o la de tu representante y el documento que lo acredita).
        - Qué datos y qué derecho quieres ejercer.

        Te responderemos en un máximo de [PLAZO DE RESPUESTA SEGÚN LA LEY VIGENTE] y, si procede, lo haremos efectivo en [PLAZO]. El área responsable es [NOMBRE DEL ÁREA O PERSONA].

        Tus datos de contacto y direcciones también los puedes corregir tú mismo en la app, en Mi cuenta.

        ## Eliminar tu cuenta

        Puedes eliminar tu cuenta cuando quieras desde la app (Mi cuenta › Eliminar mi cuenta) o escribiendo a [CORREO DE PRIVACIDAD]. Borramos tu nombre, teléfonos, correo, direcciones, ubicación y PIN. Conservamos tus pedidos y tickets, sin datos que te identifiquen, por [PLAZO] para cumplir obligaciones fiscales y contables.

        ## Cuánto tiempo guardamos tus datos

        Mientras tengas cuenta o pedidos con nosotros y, después, el tiempo que pidan las leyes fiscales y contables ([PLAZO]). Las fotos de evidencia se guardan [PLAZO DE LAS FOTOS].

        ## Cookies y rastreo

        La app no usa cookies, ni rastrea lo que haces en otras apps, ni muestra publicidad de terceros.

        ## Cambios a este aviso

        Si cambiamos este aviso te lo mostraremos en la app. Si el cambio es importante (nuevos datos o nuevas finalidades) te pediremos aceptarlo otra vez.

        ## Autoridad

        Si consideras que tus derechos no fueron atendidos puedes acudir a [AUTORIDAD DE PROTECCIÓN DE DATOS VIGENTE].
        """;

    public const string TerminosCondiciones = """
        # Términos y condiciones del servicio

        BORRADOR: este texto está en revisión por el área legal. Lo que va entre corchetes falta por llenar.

        Última actualización: [FECHA].

        ## Aceptación

        Estos términos regulan el servicio de tintorería, lavandería y planchado a domicilio de [RAZÓN SOCIAL] ("CleanCom") y el uso de su app. Al crear tu cuenta o pedir un servicio los aceptas. Si no estás de acuerdo, no uses el servicio.

        ## El servicio

        - Recogemos y entregamos en las zonas de la Ciudad de México donde tenemos cobertura. La app te dice si llegamos a tu dirección y qué días pasamos por tu zona.
        - Recogemos en el turno que elijas (mañana, tarde o cualquier hora) del día que agendaste. La hora es aproximada y puede cambiar por el tráfico o por la ruta del día.
        - Si no hay nadie para entregar o recibir las prendas, el chofer lo registra y te contactamos para reagendar. [CARGO POR VISITA FALLIDA, SI APLICA].

        ## Tu cuenta

        - Tu cuenta está ligada a tu celular. Eres responsable de tu PIN y de lo que se haga con tu cuenta; no lo compartas.
        - Mantén tus datos y direcciones al día para que podamos darte el servicio.
        - Podemos bloquear una cuenta que se use para fraude, con datos falsos o para molestar a nuestro personal.

        ## Cambios y cancelaciones

        - Puedes cambiar el día o cancelar tu recolección desde la app hasta la hora límite que la app te muestra. Después de esa hora, comunícate con nosotros.
        - CleanCom puede cambiar el día de una visita por causas de fuerza mayor o días inhábiles; te avisaremos.

        ## Precios y pago

        - Los precios de la app son de referencia. El precio final se confirma al recibir y revisar tus prendas, según el tipo, tamaño, material y el servicio que necesiten.
        - [FORMAS DE PAGO ACEPTADAS Y CUÁNDO SE PAGA].
        - [FACTURACIÓN: CÓMO SOLICITARLA].

        ## Tus prendas

        - Revisa los bolsillos antes de entregar tus prendas. CleanCom no responde por objetos olvidados en ellas.
        - Al recibirlas revisamos su estado. Si vemos manchas, roturas o desgaste te lo diremos; algunas manchas no salen.
        - Seguimos la etiqueta de cuidado de cada prenda. Las prendas sin etiqueta, muy delicadas o con adornos se procesan bajo tu responsabilidad [O SE RECHAZAN].
        - Si una prenda se daña o pierde por causa de CleanCom, responderemos hasta por [TOPE DE INDEMNIZACIÓN, POR EJEMPLO UN MÚLTIPLO DEL PRECIO DEL SERVICIO], de acuerdo con la ley.
        - Tienes [DÍAS PARA RECLAMAR] días desde la entrega para hacer un reclamo, con tu ticket.

        ## Prendas que no se recogen

        Si no podemos entregarte tus prendas y no las recoges en [DÍAS] días, [QUÉ PASA CON ELLAS].

        ## Promociones y cupones

        - Cada promoción tiene su vigencia y condiciones, que se muestran en la app.
        - Los cupones son personales, se usan una vez y no se cambian por dinero.
        - CleanCom puede terminar una promoción en cualquier momento, respetando los cupones ya entregados hasta su vencimiento.

        ## Uso de la app

        - La app es para pedir y seguir tus servicios. No la uses para fines ilegales ni intentes dañarla o entrar a cuentas de otros.
        - La app puede no estar disponible por mantenimiento o fallas; en ese caso puedes pedir tu servicio por WhatsApp al [WHATSAPP DE CLEANCOM].

        ## Privacidad

        Tus datos se tratan según el Aviso de privacidad, que puedes ver en la app.

        ## Cambios a estos términos

        Si cambiamos estos términos te lo mostraremos en la app. Si el cambio es importante te pediremos aceptarlos otra vez.

        ## Contacto y quejas

        Escríbenos a [CORREO DE ATENCIÓN] o por WhatsApp al [WHATSAPP DE CLEANCOM]. También puedes acudir a la Procuraduría Federal del Consumidor (Profeco).

        ## Ley aplicable

        Estos términos se rigen por las leyes de México. Para cualquier controversia te sometes a los tribunales de la Ciudad de México, [SALVO LO QUE DISPONGA LA LEY FEDERAL DE PROTECCIÓN AL CONSUMIDOR].
        """;
}
