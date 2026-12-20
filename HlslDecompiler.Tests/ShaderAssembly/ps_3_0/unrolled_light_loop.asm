ps_3_0
def c9, 1, 0, 0, 0
dcl_texcoord v0.xyz
dcl_texcoord1 v1.xyz
dcl_texcoord2 v2.xy
dcl_2d s0
add r0.xyz, c0.xyz, -v1.xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r1.x, r0.w
mov r1.w, c0.w
mad_sat r0.w, r0.w, -r1.w, c9.x
mul r0.xyz, r0.xyz, r1.xxx
dp3_sat r0.x, v0.xyz, r0.xyz
mul r0.xyz, r0.xxx, c4.xyz
mad r0.xyz, r0.xyz, r0.www, c8.xyz
add r1.xyz, c1.xyz, -v1.xyz
dp3 r0.w, r1.xyz, r1.xyz
rsq r1.w, r0.w
mov r2.w, c1.w
mad_sat r0.w, r0.w, -r2.w, c9.x
mul r1.xyz, r1.www, r1.xyz
dp3_sat r1.x, v0.xyz, r1.xyz
mul r1.xyz, r1.xxx, c5.xyz
mad r0.xyz, r1.xyz, r0.www, r0.xyz
add r1.xyz, c2.xyz, -v1.xyz
dp3 r0.w, r1.xyz, r1.xyz
rsq r1.w, r0.w
mov r2.w, c2.w
mad_sat r0.w, r0.w, -r2.w, c9.x
mul r1.xyz, r1.www, r1.xyz
dp3_sat r1.x, v0.xyz, r1.xyz
mul r1.xyz, r1.xxx, c6.xyz
mad r0.xyz, r1.xyz, r0.www, r0.xyz
add r1.xyz, c3.xyz, -v1.xyz
dp3 r0.w, r1.xyz, r1.xyz
rsq r1.w, r0.w
mov r2.w, c3.w
mad_sat r0.w, r0.w, -r2.w, c9.x
mul r1.xyz, r1.www, r1.xyz
dp3_sat r1.x, v0.xyz, r1.xyz
mul r1.xyz, r1.xxx, c7.xyz
mad r0.xyz, r1.xyz, r0.www, r0.xyz
texld r1, v2.xy, s0
mul oC0.xyz, r0.xyz, r1.xyz
mov oC0.w, r1.w
