vs_4_0
dcl_constantbuffer CB0[16], immediateIndexed
dcl_input v0
dcl_input v1.xyz
dcl_input v2.xy
dcl_output_siv o0, position
dcl_output o1.xyz
dcl_output o2.xy
dcl_output o2.zw
dcl_temps 2
dp4 r0.x, v0, cb0[0]
dp4 r0.y, v0, cb0[1]
dp4 r0.z, v0, cb0[2]
dp4 r0.w, v0, cb0[3]
dp4 o0.x, r0, cb0[4]
dp4 o0.y, r0, cb0[5]
dp4 o0.z, r0, cb0[6]
dp4 o0.w, r0, cb0[7]
mul r0.xyz, cb0[9].zxy, cb0[10].yzx
mad r0.xyz, cb0[9].yzx, cb0[10].zxy, -r0.xyz
dp3 r0.x, r0.xyz, cb0[8].xyz
dp3 r1.x, v1.xyz, cb0[8].xyz
dp3 r1.y, v1.xyz, cb0[9].xyz
dp3 r1.z, v1.xyz, cb0[10].xyz
div o1.xyz, r1.xyz, r0.xxx
mul r0.xyz, cb0[2].wyz, cb0[3].zwy
mad r0.xyz, cb0[2].zwy, cb0[3].wyz, -r0.xyz
dp3 r0.x, r0.xyz, cb0[1].yzw
mul r1.xyz, cb0[2].zwx, cb0[3].wxz
mad r1.xyz, cb0[2].wxz, cb0[3].zwx, -r1.xyz
dp3 r0.y, r1.xyz, cb0[1].xzw
mul r1.xyz, cb0[2].wxy, cb0[3].ywx
mad r1.xyz, cb0[2].ywx, cb0[3].wxy, -r1.xyz
dp3 r0.z, r1.xyz, cb0[1].xyw
mul r1.xyz, cb0[2].yzx, cb0[3].zxy
mad r1.xyz, cb0[2].zxy, cb0[3].yzx, -r1.xyz
dp3 r0.w, r1.xyz, cb0[1].xyz
dp4 r0.x, r0, cb0[0]
mul r0.yzw, cb0[12].zxy, cb0[13].yzx
mad r0.yzw, cb0[12].yzx, cb0[13].zxy, -r0.yzw
dp3 r0.y, r0.yzw, cb0[11].xyz
add o2.w, r0.x, r0.y
mul r0.x, cb0[14].y, cb0[15].x
mad r0.x, cb0[14].x, cb0[15].y, -r0.x
dp2 r1.x, v2.xy, cb0[14].xy
dp2 r1.y, v2.xy, cb0[15].xy
mul o2.xy, r0.xx, r1.xy
mul r0.xyz, cb0[1].zxy, cb0[2].yzx
mad r0.xyz, cb0[1].yzx, cb0[2].zxy, -r0.xyz
dp3 r0.x, r0.xyz, cb0[0].xyz
lt r0.x, r0.x, l(0)
movc o2.z, r0.x, l(-1), l(1)
ret
