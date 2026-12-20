ps_3_0
def c8, 1, 0, 0, 0
dcl_texcoord v0.xyz
dcl_texcoord1 v1.xyz
add r0.xyz, c2.xyz, -v1.xyz
nrm r1.xyz, r0.xyz
dp3_sat r0.x, v0.xyz, r1.xyz
mul r0.xyz, r0.xxx, c3.xyz
add r1.xyz, c0.xyz, -v1.xyz
nrm r2.xyz, r1.xyz
dp3_sat r0.w, v0.xyz, r2.xyz
mad r0.xyz, c1.xyz, r0.www, r0.xyz
add r1.xyz, c4.xyz, -v1.xyz
nrm r2.xyz, r1.xyz
dp3_sat r0.w, v0.xyz, r2.xyz
mad r0.xyz, c5.xyz, r0.www, r0.xyz
add r1.xyz, c6.xyz, -v1.xyz
nrm r2.xyz, r1.xyz
dp3_sat r0.w, v0.xyz, r2.xyz
mad oC0.xyz, c7.xyz, r0.www, r0.xyz
mov oC0.w, c8.x
