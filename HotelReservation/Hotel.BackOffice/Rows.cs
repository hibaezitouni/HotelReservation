namespace Hotel.BackOffice;

// Lignes affichées dans les DataGrid (noms de propriétés = titres de colonnes)
public class ClientRow { public int Id { get; set; } public string Nom { get; set; } public string Email { get; set; } public string Telephone { get; set; } public string CIN { get; set; } public bool CompteWeb { get; set; } }
public class RoomTypeRow { public int Id { get; set; } public string Nom { get; set; } public string Description { get; set; } public double PrixParNuit { get; set; } public int Capacite { get; set; } public string Image { get; set; } }
public class RoomRow { public int Id { get; set; } public string Numero { get; set; } public int Etage { get; set; } public string Type { get; set; } public bool Operationnelle { get; set; } }
public class ReservationRow { public int Id { get; set; } public string Reference { get; set; } public string Client { get; set; } public string Chambre { get; set; } public DateTime Arrivee { get; set; } public DateTime Depart { get; set; } public string Statut { get; set; } public double Total { get; set; } public double Paye { get; set; } }
public class PaymentRow { public int Id { get; set; } public string Reference { get; set; } public string Client { get; set; } public double Montant { get; set; } public string Mode { get; set; } public DateTime Date { get; set; } }
public class UserRow { public int Id { get; set; } public string Nom { get; set; } public string Email { get; set; } public string Role { get; set; } public bool Actif { get; set; } }
