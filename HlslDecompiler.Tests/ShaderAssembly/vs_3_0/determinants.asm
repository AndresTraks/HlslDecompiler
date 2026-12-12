vs_3_0
def c16, 0, -2, 1, 0
dcl_position v0
dcl_normal v1
dcl_texcoord v2
dcl_position o0
dcl_normal o1.xyz
dcl_texcoord o2.xy
dcl_texcoord1 o3.xy
dp4 r0.x, v0, c0
dp4 r0.y, v0, c1
dp4 r0.z, v0, c2
dp4 r0.w, v0, c3
dp4 o0.x, r0, c4
dp4 o0.y, r0, c5
dp4 o0.z, r0, c6
dp4 o0.w, r0, c7
mov r0.xyz, c9.xyz
mul r1.xyz, r0.zxy, c10.yzx
mad r0.xyz, r0.yzx, c10.zxy, -r1.xyz
dp3 r0.x, r0.xyz, c8.xyz
rcp r0.x, r0.x
dp3 r1.x, v1.xyz, c8.xyz
dp3 r1.y, v1.xyz, c9.xyz
dp3 r1.z, v1.xyz, c10.xyz
mul o1.xyz, r0.xxx, r1.xyz
mul r0.xy, c14.xy, v2.xy
add r0.x, r0.y, r0.x
mul r0.zw, c15.xy, v2.xy
add r0.y, r0.w, r0.z
mov r1.xy, c14.xy
mul r0.z, r1.y, c15.x
mad r0.z, r1.x, c15.y, -r0.z
mul o2.xy, r0.zz, r0.xy
mov r0, c2
mul r1.xyz, r0.yzx, c1.zxy
mad r1.xyz, c1.yzx, r0.zxy, -r1.xyz
dp3 r1.x, r1.xyz, c0.xyz
slt r1.x, r1.x, c16.x
mad o3.x, r1.x, c16.y, c16.z
mul r1.xyz, r0.wyz, c3.zwy
mad r1.xyz, r0.zwy, c3.wyz, -r1.xyz
dp3 r1.x, r1.xyz, c1.yzw
mul r2.xyz, r0.zwx, c3.wxz
mad r2.xyz, r0.wxz, c3.zwx, -r2.xyz
dp3 r1.y, r2.xyz, c1.xzw
mul r2.xyz, r0.wxy, c3.ywx
mad r2.xyz, r0.ywx, c3.wxy, -r2.xyz
dp3 r1.z, r2.xyz, c1.xyw
mul r2.xyz, r0.yzx, c3.zxy
mad r0.xyz, r0.zxy, c3.yzx, -r2.xyz
dp3 r1.w, r0.xyz, c1.xyz
dp4 r0.x, r1, c0
mov r1.xyz, c12.xyz
mul r0.yzw, r1.zxy, c13.yzx
mad r0.yzw, r1.yzx, c13.zxy, -r0.yzw
dp3 r0.y, r0.yzw, c11.xyz
add o3.y, r0.x, r0.y
