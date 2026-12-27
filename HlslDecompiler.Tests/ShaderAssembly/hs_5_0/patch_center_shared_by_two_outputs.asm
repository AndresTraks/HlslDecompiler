hs_5_0
hs_decls
dcl_input_control_point_count 4
dcl_output_control_point_count 4
dcl_tessellator_domain domain_quad
dcl_tessellator_partitioning partitioning_fractional_odd
dcl_tessellator_output_primitive output_triangle_cw
dcl_hs_max_tessfactor l(32)
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[4][0].xyz
dcl_input v[4][1].xyz
dcl_output o0.xyz
dcl_output o1.xyz
dcl_temps 1
mov r0.x, vOutputControlPointID
mov o0.xyz, v[r0.x][0].xyz
dp3 r0.y, v[r0.x][1].xyz, v[r0.x][1].xyz
rsq r0.y, r0.y
mul o1.xyz, r0.yyy, v[r0.x][1].xyz
ret
hs_fork_phase
dcl_input vPrim
dcl_input vicp[4][0].xyz
dcl_output_siv o0.x, finalQuadUeq0EdgeTessFactor
dcl_output o0.yzw
dcl_output_siv o1.x, finalQuadVeq0EdgeTessFactor
dcl_output_siv o2.x, finalQuadUeq1EdgeTessFactor
dcl_output_siv o3.x, finalQuadVeq1EdgeTessFactor
dcl_output_siv o4.x, finalQuadUInsideTessFactor
dcl_output_siv o5.x, finalQuadVInsideTessFactor
dcl_temps 2
add r0.xyz, vicp[1][0].xyz, vicp[0][0].xyz
add r0.xyz, r0.xyz, vicp[2][0].xyz
add r0.xyz, r0.xyz, vicp[3][0].xyz
mad r1.xyz, r0.xyz, l(0.25, 0.25, 0.25, 0), -cb0[1].xyz
dp3 r0.w, r1.xyz, r1.xyz
sqrt r0.w, r0.w
div r1.z, cb0[0].x, r0.w
mul r1.xy, r1.zz, l(3, 4, 0, 0)
min r1.xyw, r1.xyz, l(32, 32, 0, 32)
add r0.w, r1.z, r1.z
min o1.x, r0.w, l(32)
mov o0.x, r1.w
mov o2.x, r1.x
mov o3.x, r1.y
mov o4.x, r1.w
mov o5.x, r1.w
and r0.w, vPrim, l(1)
utof r0.w, r0.w
mad o0.yzw, r0.xyz, l(0, 0.25, 0.25, 0.25), r0.www
ret
