vs_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input v0.xyz
dcl_input v1.x
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_temps 2
mov r0.xyz, v0.xyz
mov r0.w, l(1)
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
iadd r1.x, v1.x, l(1)
itof r0.x, r1.x
mul o1.xyz, r0.xxx, v0.xyz
ret
