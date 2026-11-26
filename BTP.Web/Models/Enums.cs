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

        [Display(Name = "Cerrada")]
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

    public enum TipoCuenta
    {
        [Display(Name = "Busco empleo")]
        Candidato = 0,

        [Display(Name = "Quiero publicar vacantes (empresa)")]
        Empresa = 1
    }
}
