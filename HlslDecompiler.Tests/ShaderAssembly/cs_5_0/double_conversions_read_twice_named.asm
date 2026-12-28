cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps
dcl_constantbuffer CB0[1], immediateIndexed
dcl_uav_structured u0, 8
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 64, 1, 1
utof r0.x, vThreadID.x
mul r0.y, r0.x, cb0[0].x
add r0.x, r0.x, cb0[0].y
ftod r0.zw, r0.x
ftod r0.xy, r0.y
dadd r1.xy, -r0.zw, r0.xy
dmul r0.xy, r0.zw, r0.xy
dmul r0.zw, r1.xyxy, d(0.000000l, 0.500000l)
dadd r0.xy, r0.zw, r0.xy
store_structured u0.xy, vThreadID.xx, l(0), r0.xy
ret
