-- 메일 문구 다국어 번역 테이블.
-- 원본 스키마 백업에 빠져 있어서, 서버 코드(GetGlobalMailsQuery, GetPersonalMailsQuery)가 조회하는 컬럼 기준으로 재작성했다.
-- 컬럼 순서는 Game.Const.LangCode_UpperCase와 같다. 컬럼 길이는 임시값이다.

CREATE DATABASE  IF NOT EXISTS `th_game` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci */;
USE `th_game`;

DROP TABLE IF EXISTS `localtexts`;
CREATE TABLE `localtexts` (
  `TextKey` varchar(128) NOT NULL,
  `Text_EN` text,
  `Text_KO` text,
  `Text_JP` text,
  `Text_SC` text,
  `Text_TC` text,
  `Text_ES` text,
  `Text_GE` text,
  `Text_FR` text,
  `Text_RU` text,
  `Text_PT` text,
  `Text_VN` text,
  `Text_TH` text,
  `Text_AR` text,
  PRIMARY KEY (`TextKey`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
