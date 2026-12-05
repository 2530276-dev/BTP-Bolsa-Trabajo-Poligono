using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models
{
    public enum EstatusEmpresa
    {
        [Display(Name = "Pendiente de validación")]
        Pendiente = 0,

        [Display(Name = "Aprobada")]
        Aprobada = 1,

        [Display(Name = "Rechazada")]
        Rechazada = 2
    }

    public enum EstatusVacante
    {
        [Display(Name = "En revisión")]
        EnRevision = 0,

        [Display(Name = "Publicada")]
        Publicada = 1,

        [Display(Name = "Rechazada")]
        Rechazada = 2,

        // BTP-RN-09: la empresa la pausa; no se ve en el listado público pero conserva sus postulaciones
        [Display(Name = "Pausada")]
        Cerrada = 3
    }

    public enum EstatusPostulacion
    {
        [Display(Name = "Enviada")]
        Enviada = 0,

        [Display(Name = "En revisión")]
        EnRevision = 1,

        [Display(Name = "Entrevista")]
        Entrevista = 2,

        [Display(Name = "Contratado")]
        Contratado = 3,

        [Display(Name = "No seleccionado")]
        NoSeleccionado = 4,

        [Display(Name = "Retirada por el candidato")]
        Retirada = 5
    }

    // BTP-RN-06 / BTP-RN-18: revisión de constancias por el Centro
    public enum EstatusConstancia
    {
        [Display(Name = "Pendiente de verificación")]
        Pendiente = 0,

        [Display(Name = "Verificada por el Centro")]
        Verificada = 1,

        [Display(Name = "Rechazada")]
        Rechazada = 2
    }

    public enum TipoJornada
    {
        [Display(Name = "Tiempo completo")]
        TiempoCompleto = 0,

        [Display(Name = "Medio tiempo")]
        MedioTiempo = 1,

        [Display(Name = "Por horas")]
        PorHoras = 2,

        [Display(Name = "Fin de semana")]
        FinDeSemana = 3
    }

    // BTP-RN-08: tipo de puesto que ofrece el negocio
    public enum TipoPuesto
    {
        [Display(Name = "Empleo")]
        Empleo = 0,

        [Display(Name = "Aprendiz")]
        Aprendiz = 1,

        [Display(Name = "Por encargo o proyecto")]
        PorEncargo = 2
    }

    public enum Modalidad
    {
        [Display(Name = "Presencial")]
        Presencial = 0,

        [Display(Name = "Remoto")]
        Remoto = 1,

        [Display(Name = "Híbrido")]
        Hibrido = 2
    }

    public enum Escolaridad
    {
        [Display(Name = "Primaria")]
        Primaria = 0,

        [Display(Name = "Secundaria")]
        Secundaria = 1,

        [Display(Name = "Preparatoria / Bachillerato")]
        Preparatoria = 2,

        [Display(Name = "Carrera técnica")]
        Tecnico = 3,

        [Display(Name = "Licenciatura / Ingeniería")]
        Licenciatura = 4,

        [Display(Name = "Posgrado")]
        Posgrado = 5
    }

    // BTP-RN-05 y BTP-RN-10: franjas de horario. Se guardan combinadas (por ejemplo Mañana + Tarde = 3)
    [Flags]
    public enum Horario
    {
        [Display(Name = "Sin indicar")]
        Ninguno = 0,

        [Display(Name = "Mañana")]
        Manana = 1,

        [Display(Name = "Tarde")]
        Tarde = 2,

        [Display(Name = "Fines de semana")]
        FinesDeSemana = 4
    }

    public enum TipoCuenta
    {
        [Display(Name = "Busco empleo")]
        Candidato = 0,

        [Display(Name = "Quiero publicar vacantes (empresa)")]
        Empresa = 1
    }

    // Módulo de entrevistas: cómo será la entrevista.
    // El texto de [Display] es el mismo que se manda a COP ("Presencial" | "En línea" | "Telefónica").
    public enum ModalidadEntrevista
    {
        [Display(Name = "Presencial")]
        Presencial = 0,

        [Display(Name = "En línea")]
        EnLinea = 1,

        [Display(Name = "Telefónica")]
        Telefonica = 2
    }

    // Módulo de entrevistas: en qué va la entrevista.
    // El texto de [Display] es el mismo que se manda a COP.
    public enum EstadoEntrevista
    {
        [Display(Name = "Programada")]
        Programada = 0,

        [Display(Name = "Confirmada")]
        Confirmada = 1,

        [Display(Name = "Cambio solicitado")]
        CambioSolicitado = 2,

        [Display(Name = "Cancelada")]
        Cancelada = 3,

        [Display(Name = "Realizada")]
        Realizada = 4
    }

    // Integración con COP: qué hay que hacer con la entrevista en COP
    public enum OperacionCop
    {
        // PUT: crear o actualizar
        Guardar = 0,

        // DELETE: borrar
        Borrar = 1
    }
}
