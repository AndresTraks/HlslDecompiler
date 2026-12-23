cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps | enable11_1DoubleExtensions
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 4
dcl_uav_structured u0, 8
dcl_temps 4
dcl_thread_group 1, 1, 1
dmov r0, d(0.000000l, 0.000000l)
dmov r1.xy, d(-INFl, 0.000000l)
mov r1.z, l(0)
loop
uge r1.w, r1.z, cb0[0].x
breakc_nz r1.w
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r1.w, r1.z, l(0), t0.x
ftod r2.xy, r1.w
dadd r2.zw, -r0.zwzw, r2.xyxy
dadd r3.xy, r0.xy, r2.zw
dadd r3.zw, -r0.xyxy, r3.xyxy
dadd r0.zw, -r2.zwzw, r3.zwzw
dmax r1.xy, r1.xy, r2.xy
iadd r1.z, r1.z, l(1)
dmov r0.xy, r3.xy
endloop
dmov r0.zw, r1.xyxy
mov r1.xy, r0.xy
store_structured u0.xy, l(0), l(0), r1.xy
mov r1.xy, r0.zw
store_structured u0.xy, l(1), l(0), r1.xy
dlt r1.x, cb0[0].zw, r0.xy
and r1.x, r1.x, l(0x3f800000)
ftod r1.xy, r1.x
store_structured u0.xy, l(2), l(0), r1.xy
dmul r0.xy, r0.xy, d(0.500000l, 0.000000l)
dtoi r0.x, r0.xy
itod r0.xy, r0.x
store_structured u0.xy, l(3), l(0), r0.xy
dtou r0.x, |r0.zw|
utod r0.xy, r0.x
store_structured u0.xy, l(4), l(0), r0.xy
ret
