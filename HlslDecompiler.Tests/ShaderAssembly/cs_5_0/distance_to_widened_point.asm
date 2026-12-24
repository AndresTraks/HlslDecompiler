cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_structured t0, 12
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_input vThreadID.xy
dcl_temps 2
dcl_thread_group 8, 8, 1
utof r0.xy, vThreadID.xy
mov r0.z, l(0)
mov r0.w, l(0)
mov r1.x, l(0)
loop
uge r1.y, r1.x, cb0[0].x
breakc_nz r1.y
ld_structured_indexable(structured_buffer, stride=12)(mixed,mixed,mixed,mixed) r1.yzw, r1.xxx, l(0), t0.xyz
add r1.yzw, -r0.xyz, r1.yzw
dp3 r1.y, r1.yzw, r1.yzw
sqrt r1.y, r1.y
add r0.w, r0.w, r1.y
iadd r1.x, r1.x, l(1)
endloop
store_uav_typed u0, vThreadID.x, r0.w
ret
