vs_2_0
def c16, 0, 1, 0, 0
dcl_position v0
dcl_normal v1
dcl_texcoord v2
dp4 oPos.x, v0, c0
dp4 oPos.y, v0, c1
dp4 oPos.z, v0, c2
dp4 oPos.w, v0, c3
dp3 r0.x, v1.xyz, c12.xyz
dp3 r0.y, v1.xyz, c13.xyz
dp3 r0.z, v1.xyz, c14.xyz
nrm r1.xyz, r0.xyz
dp4 r0.x, v0, c12
dp4 r0.y, v0, c13
dp4 r0.z, v0, c14
add r2.xyz, -r0.xyz, c4.xyz
dp3 r0.w, r2.xyz, r2.xyz
rsq r0.w, r0.w
mul r2.xyz, r0.www, r2.xyz
rcp r0.w, r0.w
mul r0.w, r0.w, r0.w
mov r3.y, c16.y
mad r0.w, r0.w, c4.w, r3.y
rcp r0.w, r0.w
dp3 r1.w, r1.xyz, r2.xyz
max r1.w, r1.w, c16.x
mul r2.xyz, r1.www, c8.xyz
mad r2.xyz, r2.xyz, r0.www, c15.xyz
add r3.xzw, -r0.xyz, c5.xyz
dp3 r0.w, r3.xzw, r3.xzw
rsq r0.w, r0.w
mul r3.xzw, r0.www, r3.xzw
rcp r0.w, r0.w
mul r0.w, r0.w, r0.w
mad r0.w, r0.w, c5.w, r3.y
rcp r0.w, r0.w
dp3 r1.w, r1.xyz, r3.xzw
max r1.w, r1.w, c16.x
mul r3.xzw, r1.www, c9.xyz
mad r2.xyz, r3.xzw, r0.www, r2.xyz
add r3.xzw, -r0.xyz, c6.xyz
add r0.xyz, -r0.xyz, c7.xyz
dp3 r0.w, r3.xzw, r3.xzw
rsq r0.w, r0.w
mul r3.xzw, r0.www, r3.xzw
rcp r0.w, r0.w
mul r0.w, r0.w, r0.w
mad r0.w, r0.w, c6.w, r3.y
rcp r0.w, r0.w
dp3 r1.w, r1.xyz, r3.xzw
max r1.w, r1.w, c16.x
mul r3.xzw, r1.www, c10.xyz
mad r2.xyz, r3.xzw, r0.www, r2.xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul r0.xyz, r0.www, r0.xyz
rcp r0.w, r0.w
mul r0.w, r0.w, r0.w
mad r0.w, r0.w, c7.w, r3.y
rcp r0.w, r0.w
dp3 r0.x, r1.xyz, r0.xyz
max r0.x, r0.x, c16.x
mul r0.xyz, r0.xxx, c11.xyz
mad oD0.xyz, r0.xyz, r0.www, r2.xyz
mov oD0.w, c16.y
mov oT0.xy, v2.xy
