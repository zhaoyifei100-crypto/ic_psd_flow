1. Parse DeviceInterface and DgvLine XML fields, preserving register masks, signed shifts and index values.
2. Use FTI2CPort addressing with a shared mock/PyFtdi bus and masked field writes.
3. Parse ScriptFileExt chapters and paragraphs, expand includes before execution and expose a dry run.
4. Test the five handoff scripts and the supplied register map offline. Check GSV6221 separately.
