import sys
import logging
from typing import Tuple, Dict, Any
from datetime import datetime
import pandas as pd
import requests
import math
import io
import pyodbc
from io import BytesIO

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
sys.stderr = io.TextIOWrapper(sys.stderr.buffer, encoding='utf-8')

# Configuration du logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(levelname)s - %(message)s',
    handlers=[
        logging.FileHandler('stock_management.log'),
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger(__name__)

# CONFIGURATION
CONFIG = {
    'DATA_URL': "https://raw.githubusercontent.com/kevinefirst/VILLAGEREACH-STOCKAGE/main/STOCKAGE.xlsx",
    'COLONNES': ["PRES", "REGION", "DISTRICT", "SITE", "CODE_PRODUIT", "SDU", "CMM"],
    'DICT_PRODUITS': {
        "3120044": "PRESERVATIF MASCULIN",
        "3120008": "DIU POST PARTUM"
    },
    'DB_CONFIG': {
        'DRIVER': '{SQL Server}',
        'SERVER': r'DESKTOP-U351MIA\SQLEXPRESS',
        'DATABASE': 'db_ORAU',
        'TRUSTED_CONNECTION': 'yes'
    },
    'TIMEOUT': 30,  # Timeout pour les requêtes HTTP
    'BATCH_SIZE': 1000  # Taille des lots pour insertion SQL
}


class DatabaseConnection:
    """Context manager pour gérer les connexions SQL Server"""
    
    def __init__(self, config: Dict[str, str]):
        self.config = config
        self.conn = None
        self.cursor = None
    
    def __enter__(self):
        connection_string = (
            f"DRIVER={self.config['DRIVER']};"
            f"SERVER={self.config['SERVER']};"
            f"DATABASE={self.config['DATABASE']};"
            f"Trusted_Connection={self.config['TRUSTED_CONNECTION']};"
        )
        try:
            self.conn = pyodbc.connect(connection_string)
            self.cursor = self.conn.cursor()
            logger.info("Connexion à la base de données établie")
            return self.conn, self.cursor
        except pyodbc.Error as e:
            logger.error(f"Erreur de connexion à la base de données: {e}")
            raise
    
    def __exit__(self, exc_type, exc_val, exc_tb):
        if self.cursor:
            self.cursor.close()
        if self.conn:
            if exc_type is None:
                self.conn.commit()
                logger.info("Transaction validée")
            else:
                self.conn.rollback()
                logger.warning("Transaction annulée suite à une erreur")
            self.conn.close()
            logger.info("Connexion à la base de données fermée")


class StockManager:
    """Classe principale pour gérer les opérations de stock"""
    
    def __init__(self, config: Dict[str, Any]):
        self.config = config
    
    def charger_donnees_stock(self) -> pd.DataFrame:
        """
        Charge les données depuis l'URL Excel
        
        Returns:
            DataFrame avec les données de stock
        
        Raises:
            requests.RequestException: Si le téléchargement échoue
            ValueError: Si les données sont invalides
        """
        try:
            logger.info(f"Téléchargement des données depuis {self.config['DATA_URL']}")
            response = requests.get(
                self.config['DATA_URL'],
                timeout=self.config['TIMEOUT']
            )
            response.raise_for_status()
            
            df = pd.read_excel(BytesIO(response.content))
            logger.info(f"Données chargées: {len(df)} lignes")
            
            # Validation des colonnes requises
            colonnes_manquantes = set(self.config['COLONNES']) - set(df.columns)
            if colonnes_manquantes:
                raise ValueError(f"Colonnes manquantes: {colonnes_manquantes}")
            
            # Nettoyage et transformation
            df["CODE_PRODUIT"] = df["CODE_PRODUIT"].astype(str).str.strip()
            df["PRODUIT"] = df["CODE_PRODUIT"].map(
                self.config['DICT_PRODUITS']
            ).fillna("AUTRE")
            
            # Sélection des colonnes et gestion des valeurs nulles
            df_clean = df[self.config['COLONNES']].copy()
            df_clean = df_clean.fillna(0)
            
            logger.info("Données nettoyées avec succès")
            return df_clean
            

        except requests.RequestException as e:
            logger.error(f"Erreur lors du téléchargement des données: {e}")
            raise
        except Exception as e:
            logger.error(f"Erreur lors du chargement des données: {e}")
            raise
    
    def traitement_donnees(self, df: pd.DataFrame) -> pd.DataFrame:
        """
        Traite les données de stock et calcule les quantités à distribuer/recevoir
        
        Args:
            df: DataFrame avec les données brutes
            
        Returns:
            DataFrame avec les calculs de distribution
        """
        logger.info("Début du traitement des données")
        
        # Conversion des types numériques
        df["SDU"] = pd.to_numeric(df["SDU"], errors="coerce").fillna(0)
        df["CMM"] = pd.to_numeric(df["CMM"], errors="coerce").fillna(0)
        
        # Initialisation des colonnes calculées
        colonnes_calc = ["MSD", "QTE_A_DISTRIBUER", "QTE_A_RECEVOIR", 
                        "QR_AJUSTEE", "QD_AJUSTEE"]
        for col in colonnes_calc:
            df[col] = 0.0
        
        # Calculs vectorisés autant que possible
        # MSD = Stock disponible / Consommation moyenne mensuelle
        mask_cmm_non_zero = df["CMM"] != 0
        df.loc[mask_cmm_non_zero, "MSD"] = (
            df.loc[mask_cmm_non_zero, "SDU"] / 
            df.loc[mask_cmm_non_zero, "CMM"]
        ).round(1)
        
        # Calculs pour CMM == 0
        mask_cmm_zero = df["CMM"] == 0
        mask_sdu_zero = (df["SDU"] == 0) & mask_cmm_zero
        mask_sdu_gt_2 = (df["SDU"] > 2) & mask_cmm_zero
        
        df.loc[mask_sdu_zero, "QTE_A_RECEVOIR"] = 2
        df.loc[mask_sdu_gt_2, "QTE_A_DISTRIBUER"] = df.loc[mask_sdu_gt_2, "SDU"] - 2
        
        # Calculs pour CMM != 0
        mask_msd_gte_5 = (df["MSD"] >= 5) & mask_cmm_non_zero
        mask_msd_lt_1 = (df["MSD"] < 1) & mask_cmm_non_zero
        
        df.loc[mask_msd_gte_5, "QTE_A_DISTRIBUER"] = (
            df.loc[mask_msd_gte_5, "SDU"] - 
            (4 * df.loc[mask_msd_gte_5, "CMM"])
        )
        df.loc[mask_msd_lt_1, "QTE_A_RECEVOIR"] = (
            (2 * df.loc[mask_msd_lt_1, "CMM"]) - 
            df.loc[mask_msd_lt_1, "SDU"]
        )
        
        # Ajustements par code produit
        self._ajuster_quantites(df)
        
        logger.info(f"Traitement terminé: {len(df)} lignes traitées")
        return df
    
    def _ajuster_quantites(self, df: pd.DataFrame) -> None:
        """Ajuste les quantités selon les codes produits"""
        mask_qr_gt_0 = df["QTE_A_RECEVOIR"] > 0
        
        # Ajustement pour PRESERVATIF MASCULIN (par 144)
        mask_3120044 = (df["CODE_PRODUIT"] == "3120044") & mask_qr_gt_0
        df.loc[mask_3120044, "QR_AJUSTEE"] = (
            (df.loc[mask_3120044, "QTE_A_RECEVOIR"] / 144).apply(math.ceil) * 144
        )
        
        # Ajustement pour DIU POST PARTUM (par 2)
        mask_3120008 = (df["CODE_PRODUIT"] == "3120008") & mask_qr_gt_0
        df.loc[mask_3120008, "QR_AJUSTEE"] = (
            (df.loc[mask_3120008, "QTE_A_RECEVOIR"] / 2).apply(math.ceil) * 2
        )
        
        # Autres produits: pas d'ajustement
        mask_autres = mask_qr_gt_0 & ~mask_3120044 & ~mask_3120008
        df.loc[mask_autres, "QR_AJUSTEE"] = df.loc[mask_autres, "QTE_A_RECEVOIR"]
        
        # QD_AJUSTEE = QTE_A_DISTRIBUER
        df["QD_AJUSTEE"] = df["QTE_A_DISTRIBUER"]
    
    def calculer_distribution(self, df: pd.DataFrame) -> pd.DataFrame:
        """
        Calcule la distribution optimale entre sites donneurs et receveurs
        
        Args:
            df: DataFrame avec les quantités calculées
            
        Returns:
            DataFrame avec les paires donneur-receveur et quantités
        """
        logger.info("Calcul de la distribution")
        
        receveurs = df[df["QR_AJUSTEE"] > 0].copy()
        donneurs = df[df["QD_AJUSTEE"] > 0].copy()
        
        if receveurs.empty:
            logger.info("Aucun site receveur identifié")
            return pd.DataFrame()
        
        if donneurs.empty:
            logger.warning("Aucun site donneur disponible")
            return pd.DataFrame()
        
        donneurs["RESTE"] = donneurs["QD_AJUSTEE"]
        distribution = []
        
        # Grouper par code produit pour optimiser
        for code_produit in receveurs["CODE_PRODUIT"].unique():
            receveurs_produit = receveurs[receveurs["CODE_PRODUIT"] == code_produit]
            donneurs_produit = donneurs[
                (donneurs["CODE_PRODUIT"] == code_produit) & 
                (donneurs["RESTE"] > 0)
            ].copy()
            
            for _, rec in receveurs_produit.iterrows():
                besoin = rec["QR_AJUSTEE"]
                
                # Trouver les donneurs ayant assez de stock
                candidats = donneurs_produit[donneurs_produit["RESTE"] >= besoin]
                
                if candidats.empty:
                    logger.debug(
                        f"Aucun donneur trouvé pour {rec['SITE']} "
                        f"(besoin: {besoin})"
                    )
                    continue
                
                # Prendre le premier donneur disponible
                donneur = candidats.iloc[0]
                
                distribution.append({
                    "CODE_PRODUIT": rec["CODE_PRODUIT"],
                    "SITE_DONNEUR": donneur["SITE"],
                    "SITE_RECEVEUR": rec["SITE"],
                    "REGION_DONNEUR": donneur["REGION"],
                    "REGION_RECEVEUR": rec["REGION"],
                    "DISTRICT_DONNEUR": donneur["DISTRICT"],                                                    
                    "DISTRICT_RECEVEUR": rec ["DISTRICT"],
                    "PRES_DONNEUR": donneur["PRES"],
                    "PRES_RECEVEUR": rec ["PRES"],



                    "QTE": besoin
                })
                
                # Mettre à jour le stock restant du donneur
                idx = donneur.name
                donneurs_produit.at[idx, "RESTE"] -= besoin
                donneurs.at[idx, "RESTE"] -= besoin
        
        df_distribution = pd.DataFrame(distribution)
        logger.info(f"Distribution calculée: {len(df_distribution)} transferts")
        
        return df_distribution
    
    def sauvegarder_donnees(self, df_traite: pd.DataFrame, 
                           df_distribution: pd.DataFrame) -> None:
        """
        Sauvegarde les données dans SQL Server
        
        Args:
            df_traite: DataFrame avec les données traitées
            df_distribution: DataFrame avec la distribution
        """
        logger.info("Sauvegarde des données dans SQL Server")
        
        with DatabaseConnection(self.config['DB_CONFIG']) as (conn, cursor):
            try:
                # Vider les tables
                cursor.execute("DELETE FROM StockTraite")
                logger.info("Table StockTraite vidée")
                
                # Insertion par lots pour StockTraite
                self._insert_batch(
                    cursor, 
                    "StockTraite",
                    df_traite,
                    """
                    INSERT INTO StockTraite(
                        PRES, REGION, DISTRICT, SITE, CODE_PRODUIT, 
                        SDU, CMM, MSD, QTE_A_DISTRIBUER, QTE_A_RECEVOIR, 
                        QR_AJUSTEE, QD_AJUSTEE
                    ) VALUES (?,?,?,?,?,?,?,?,?,?,?,?)
                    """
                )
                
                # Sauvegarder la distribution si elle existe
                if not df_distribution.empty:
                    cursor.execute("DELETE FROM Distribution")
                    logger.info("Table Distribution vidée")
                    
                    self._insert_batch(
                        cursor,
                        "Distribution",
                        df_distribution,
                        """
                        INSERT INTO Distribution(
                            CODE_PRODUIT, SITE_DONNEUR, SITE_RECEVEUR,
                            REGION_DONNEUR,                                 REGION_RECEVEUR,DISTRICT_DONNEUR, DISTRICT_RECEVEUR, PRES_DONNEUR, PRES_RECEVEUR, QTE
                        ) VALUES (?,?,?,?,?,?,?,?,?,?)
                        """
                    )
                
                logger.info("Données sauvegardées avec succès")
                
            except pyodbc.Error as e:
                logger.error(f"Erreur lors de la sauvegarde: {e}")
                raise

             
    def sauvegarder_stock_brut(self, df: pd.DataFrame) -> None:
        """
        Sauvegarde les données brutes importées dans SQL Server
        Args:
            df: DataFrame avec les données brutes
        """
        logger.info("Sauvegarde des données brutes dans SQL Server")
        
        with DatabaseConnection(self.config['DB_CONFIG']) as (conn, cursor):
            try:
                # Vider la table StockBrut
                cursor.execute("DELETE FROM StockBrut")
                logger.info("Table StockBrut vidée")
                
                # Insertion par lots pour StockBrut
                self._insert_batch(
                    cursor,
                    "StockBrut",
                    df,
                    """
                    INSERT INTO StockBrut(
                        PRES, REGION, DISTRICT, SITE, CODE_PRODUIT, SDU, CMM
                    ) VALUES (?,?,?,?,?,?,?)
                    """
                )
                
                logger.info("Données brutes sauvegardées avec succès")
            except pyodbc.Error as e:
                logger.error(f"Erreur lors de la sauvegarde des données brutes: {e}")
                raise

    def _insert_batch(self, cursor: pyodbc.Cursor, table_name: str,
                     df: pd.DataFrame, sql: str) -> None:
        """
        Insère les données par lots pour optimiser les performances
        
        Args:
            cursor: Curseur SQL
            table_name: Nom de la table
            df: DataFrame à insérer
            sql: Requête SQL d'insertion
        """
        total_rows = len(df)
        batch_size = self.config['BATCH_SIZE']
        
        for start_idx in range(0, total_rows, batch_size):
            end_idx = min(start_idx + batch_size, total_rows)
            batch = df.iloc[start_idx:end_idx]
            
            # Préparer les données pour l'insertion
            rows = [tuple(row) for row in batch.values]
            cursor.executemany(sql, rows)
            
            logger.debug(
                f"{table_name}: Inséré {end_idx}/{total_rows} lignes"
            )


    
    def run(self, action: str) -> Tuple[pd.DataFrame, pd.DataFrame]:
        """
        Exécute le pipeline complet
        
        Args:
            action: Type d'action à exécuter (pour extension future)
            
        Returns:
            Tuple (données traitées, distribution)
        """
        logger.info(f"Début de l'exécution - Action: {action}")
        start_time = datetime.now()
        
        try:
            # Charger les données
            df = self.charger_donnees_stock()

            # Sauvegarder les données brutes
            self.sauvegarder_stock_brut(df)
            
            # Traiter les données
            df_traite = self.traitement_donnees(df)
            
            # Calculer la distribution
            df_distribution = self.calculer_distribution(df_traite)
            
            # Sauvegarder dans la base de données
            self.sauvegarder_donnees(df_traite, df_distribution)
 
                   
            # Statistiques finales
            duration = (datetime.now() - start_time).total_seconds()
            logger.info(f"Exécution terminée en {duration:.2f}s")
            logger.info(f"Lignes traitées: {len(df_traite)}")
            logger.info(f"Transferts planifiés: {len(df_distribution)}")
            
            return df_traite, df_distribution
            
        except Exception as e:
            logger.error(f"Erreur lors de l'exécution: {e}")
            raise


def main():
    """Point d'entrée principal"""
    if len(sys.argv) < 2:
        logger.error("Aucune action spécifiée")
        print("Usage: python stock_management_improved.py <action>")
        print("  action: process (traitement standard)")
        sys.exit(1)
    
    action = sys.argv[1]
    
    try:
        manager = StockManager(CONFIG)
        df_traite, df_distribution = manager.run(action)
        
        print(f"\n✓ Action '{action}' terminée avec succès!")
        print(f"  - {len(df_traite)} lignes traitées")
        print(f"  - {len(df_distribution)} transferts planifiés")
        
    except Exception as e:
        logger.error(f"Échec de l'exécution: {e}")
        print(f"\n✗ Erreur: {e}")
        sys.exit(1)


if __name__ == "__main__":
    main() 