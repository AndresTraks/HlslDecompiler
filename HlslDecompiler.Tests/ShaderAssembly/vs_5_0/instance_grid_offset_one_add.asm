vs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[9], immediateIndexed
dcl_input v0.xyz
dcl_input v1.xyz
dcl_input_sgv v2.x, vertex_id
dcl_input_sgv v3.x, instance_id
dcl_output_siv o0, position
dcl_output_siv o1.x, clip_distance
dcl_output o2.xyz
dcl_output o3.x
dcl_temps 2
and r0.x, v3.x, l(7)
ushr r0.y, v3.x, l(3)
utof r0.xz, r0.xy
add r0.xz, r0.xz, r0.xz
mov r0.yw, l(0, 0, 0, 1)
add r0.xyz, r0.xyz, v0.xyz
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[1]
dp4 r1.z, r0, cb0[2]
dp4 r1.w, r0, cb0[3]
dp4 o0.x, r1, cb0[4]
dp4 o0.y, r1, cb0[5]
dp4 o0.z, r1, cb0[6]
dp4 o0.w, r1, cb0[7]
dp4 o1.x, r1, cb0[8]
dp3 o2.x, v1.xyz, cb0[0].xyz
dp3 o2.y, v1.xyz, cb0[1].xyz
dp3 o2.z, v1.xyz, cb0[2].xyz
ishl r0.x, v3.x, l(16)
or o3.x, r0.x, v2.x
ret
