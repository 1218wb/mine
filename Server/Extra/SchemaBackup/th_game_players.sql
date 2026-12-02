CREATE DATABASE  IF NOT EXISTS `th_game` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci */;
USE `th_game`;
-- MySQL dump 10.13  Distrib 8.0.17, for Win64 (x86_64)
--
-- Host: 192.168.0.10    Database: th_game
-- ------------------------------------------------------
-- Server version	8.0.13

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `players`
--

DROP TABLE IF EXISTS `players`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `players` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `AccountKey` varchar(255) CHARACTER SET latin1 COLLATE latin1_swedish_ci NOT NULL,
  `DeviceId` varchar(255) NOT NULL,
  `Nickname` char(32) NOT NULL,
  `Lv` int(11) NOT NULL,
  `Exp` int(11) NOT NULL,
  `Money` bigint(20) NOT NULL,
  `Ruby` int(11) NOT NULL,
  `LoginTime` datetime NOT NULL,
  `LgTier` int(11) NOT NULL,
  `LgScore` bigint(20) NOT NULL,
  `LgScoreTime` datetime NOT NULL,
  `LgTier2` int(11) NOT NULL,
  `LgScore2` bigint(20) NOT NULL,
  `LgScoreTime2` datetime NOT NULL,
  `LgReward` bigint(20) NOT NULL,
  `LgRewardDayNo` int(11) NOT NULL,
  `LgRank` tinyint(2) NOT NULL,
  `FreeGiftTime` datetime NOT NULL,
  `ProfileJ` varchar(255) NOT NULL,
  `HandCntStatsJ` varchar(255) NOT NULL,
  `HandMaxStatsJ` varchar(255) NOT NULL,
  `GmailStatusJ` varchar(255) NOT NULL,
  `FriendsNoti` tinyint(2) NOT NULL,
  `MailNoti` tinyint(2) NOT NULL,
  `FrGiftsRecv` tinyint(2) NOT NULL,
  `FrGiftsRecvDay` smallint(3) NOT NULL,
  `PurchasingId` int(11) NOT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_LoginId` (`AccountKey` DESC) USING BTREE,
  KEY `IX_Nickname` (`Nickname` DESC) USING BTREE
) ENGINE=InnoDB AUTO_INCREMENT=13995 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2019-10-14 18:40:16
