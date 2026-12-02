set SRC_DIR=Source
set DST_DIR=Protocol/Classes

protoc -I=%SRC_DIR% --csharp_out=%DST_DIR% %SRC_DIR%/ErrorCode.proto %SRC_DIR%/Enums.proto %SRC_DIR%/Entities.proto %SRC_DIR%/Actions.proto %SRC_DIR%/Sync.proto

pause

