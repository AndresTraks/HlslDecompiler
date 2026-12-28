ds_5_0
dcl_input_control_point_count 4
dcl_tessellator_domain domain_isoline
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_input vDomain.xy
dcl_input vicp[4][0].xyz
dcl_output_siv o0, position
dcl_temps 2
add r0.x, -vDomain.x, l(1)
mul r0.y, r0.x, l(3)
mul r0.z, r0.x, r0.y
mul r0.z, r0.z, vDomain.x
mul r1.xyz, r0.zzz, vicp[1][0].xyz
mul r0.z, r0.x, r0.x
mul r0.x, r0.x, r0.z
mad r0.xzw, r0.xxx, vicp[0][0].xyz, r1.xyz
mul r1.x, vDomain.x, vDomain.x
mul r0.y, r0.y, r1.x
mul r1.x, r1.x, vDomain.x
mad r0.xyz, r0.yyy, vicp[2][0].xyz, r0.xzw
mad r0.xyz, r1.xxx, vicp[3][0].xyz, r0.xyz
mad r0.y, vDomain.y, l(0.100000001), r0.y
mov r0.w, l(1)
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
dp4 o0.w, r0, cb0[3]
ret
