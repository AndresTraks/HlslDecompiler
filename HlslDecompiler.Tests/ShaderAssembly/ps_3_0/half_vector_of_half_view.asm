ps_3_0
def c3, 2, -1, 0, 0
dcl_texcoord v0.xy
dcl_texcoord1_pp v1.xyz
dcl_2d s0
dcl_2d s1
dp3_pp r0.x, v1.xyz, v1.xyz
rsq_pp r0.x, r0.x
mad r0.xyz, v1.xyz, r0.xxx, c0.xyz
nrm_pp r1.xyz, r0.xyz
texld r0, v0.xy, s1
mad_pp r0.xyz, r0.xyz, c3.xxx, c3.yyy
dp3_sat r0.w, r0.xyz, r1.xyz
dp3_sat_pp r0.x, r0.xyz, c0.xyz
pow_pp r1.x, r0.w, c2.x
mul r0.yzw, r1.xxx, c1.xyz
texld_pp r1, v0.xy, s0
mad_pp oC0.xyz, r1.xyz, r0.xxx, r0.yzw
mov_pp oC0.w, r1.w
