hs_5_0
hs_decls
dcl_input_control_point_count 3
dcl_output_control_point_count 3
dcl_tessellator_domain domain_tri
dcl_tessellator_partitioning partitioning_integer
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[3][0]
dcl_output o0
dcl_temps 1
mov r0.x, vOutputControlPointID
add o0, v[r0.x][0], v[r0.x][0]
ret
hs_fork_phase
dcl_input vocp[3][0].x
dcl_output_siv o0.x, finalTriUeq0EdgeTessFactor
mov o0.x, vocp[0][0].x
ret
hs_fork_phase
dcl_input vocp[3][0].y
dcl_output_siv o1.x, finalTriVeq0EdgeTessFactor
mov o1.x, vocp[1][0].y
ret
hs_fork_phase
dcl_input vocp[3][0].z
dcl_output_siv o2.x, finalTriWeq0EdgeTessFactor
mov o2.x, vocp[2][0].z
ret
hs_fork_phase
dcl_input vicp[3][0].w
dcl_output_siv o3.x, finalTriInsideTessFactor
mov o3.x, vicp[0][0].w
ret
