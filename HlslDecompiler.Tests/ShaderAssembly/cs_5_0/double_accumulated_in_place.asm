cs_5_0
dcl_globalFlags refactoringAllowed | enableDoublePrecisionFloatOps | enable11_1DoubleExtensions
dcl_uav_structured u0, 8
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 8, 1, 1
dmov r0.xy, d(0.000000l, 0.000000l)
mov r0.z, l(0)
loop
uge r0.w, r0.z, vThreadID.x
breakc_nz r0.w
utod r1.xy, r0.z
dmul r1.xy, r1.xy, d(0.500000l, 0.000000l)
dadd r0.xy, r0.xy, r1.xy
iadd r0.z, r0.z, l(1)
endloop
store_structured u0.xy, vThreadID.xx, l(0), r0.xy
ret
