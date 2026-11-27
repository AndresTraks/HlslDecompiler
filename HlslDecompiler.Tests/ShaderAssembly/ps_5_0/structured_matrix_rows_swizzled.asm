ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_structured t0, 36
dcl_input_ps linear v0.xyz
dcl_input_ps constant v1.x
dcl_output o0
dcl_temps 4
mov o0.w, l(1)
ld_structured_indexable(structured_buffer, stride=36)(mixed,mixed,mixed,mixed) r0.xyz, v1.xxx, l(0), t0.yxz
mov r1.x, r0.y
ld_structured_indexable(structured_buffer, stride=36)(mixed,mixed,mixed,mixed) r2.xyz, v1.xxx, l(12), t0.xzy
mov r1.y, r2.x
ld_structured_indexable(structured_buffer, stride=36)(mixed,mixed,mixed,mixed) r3.xyz, v1.xxx, l(24), t0.xyz
mov r1.z, r3.x
dp3 o0.x, r1.xyz, v0.xyz
mov r2.x, r0.z
mov r0.y, r2.z
mov r0.z, r3.y
mov r2.z, r3.z
dp3 o0.z, r2.xyz, v0.xyz
dp3 o0.y, r0.xyz, v0.xyz
ret
