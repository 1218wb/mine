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
-- Dumping routines for database 'th_game'
--
/*!50003 DROP PROCEDURE IF EXISTS `CcuInsert` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'STRICT_TRANS_TABLES,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`ukyang`@`%` PROCEDURE `CcuInsert`(in i_Id int, in i_MinuteIdx int, in i_UserCnt int)
begin

declare countsM JSON;
declare i int default 0;

# 해당 키가 없으면 countsHourly에 24길이 배열을, countsMinutely에 60분 x 24시간 = 1440길이의 배열을 생성한다.
set countsM = (select MinutelyData from ccu where id=i_Id);
if countsM is null then
	begin
		declare str varchar(6000) default '';
        set i = 0;
		set str = '[';
		while i < 24 do
			if i != 0 then
				set str = concat(str, ',');
			end if;
			set str = concat(str, '-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1');
			set i = i + 1;
		end while;
        set countsM = concat(str, ']');
		insert into ccu(id, MinutelyData, HourlyData) values (i_Id, countsM, '[-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1]');
    end;
end if;

# i_Idx위치의 값을 교체한다.

# countsHourly 시간 평균값 삽입
begin
	declare hourIdx int;
    declare minMod int;
	declare iEnd int;
	declare sum int;
    declare counter int;
    declare ave int;
    declare val int;
    set hourIdx = i_MinuteIdx / 60;
    #set minMod = i_MinuteIdx % 60;
	set i = hourIdx * 60;
    set iEnd = i + 60; #minMod;
    set sum = 0;
    set counter = 0;
    set ave = 0;
    
    while (i < iEnd) do
		set val = json_extract(countsM, concat('$[', i, ']'));
        if (i = i_MinuteIdx) then
			set val = i_UserCnt;
        end if;
        if (val != -1) then
			set sum = sum + val;
            set counter = counter + 1;
		end if;
		set i = i + 1;
    end while;
    
	if (counter != 0) then
		set ave = sum / counter;
	end if;
    
	update ccu set MinutelyData=json_replace(MinutelyData, CONCAT('$[',i_MinuteIdx,']'), i_UserCnt), HourlyData=json_replace(HourlyData, CONCAT('$[',hourIdx,']'), ave) where id=i_Id;

end;
   
end ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2019-10-14 18:40:20
