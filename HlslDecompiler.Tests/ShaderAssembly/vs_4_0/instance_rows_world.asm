vs_4_0
dcl_constantbuffer CB0[5], immediateIndexed
dcl_input v0.xyz
dcl_input v1.xyz
dcl_input v2
dcl_input v3
dcl_input v4
dcl_input v5
dcl_input_sgv v6.x, instance_id
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2
dcl_temps 2
utof r0.x, v6.x
mad r0.y, r0.x, l(0.370000005), cb0[4].x
mul r0.x, r0.x, l(0.617999971)
frc r0.x, r0.x
mad r0.x, r0.x, l(0.200000003), l(0.800000012)
mul o2, r0.x, v5
sincos r0.x, null, r0.y
mul r0.x, r0.x, v0.y
mul r0.x, r0.x, l(0.100000001)
mov r0.yzw, l(0, 0, 0, 1)
add r0.xyz, r0.xyz, v0.xyz
dp4 r1.x, v2, r0
dp4 r1.y, v3, r0
dp4 r1.z, v4, r0
mov r1.w, l(1)
dp4 o0.x, r1, cb0[0]
dp4 o0.y, r1, cb0[1]
dp4 o0.z, r1, cb0[2]
dp4 o0.w, r1, cb0[3]
dp3 r0.x, v2.xyz, v1.xyz
dp3 r0.y, v3.xyz, v1.xyz
dp3 r0.z, v4.xyz, v1.xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul o1.xyz, r0.www, r0.xyz
ret
