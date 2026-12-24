float weights[5];
float2 texel;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(scene, texcoord + float2(-1, 0) * texel.xy);
	float4 t1 = tex2D(scene, texcoord + float2(-2, 0) * texel.xy);
	float4 t2 = tex2D(scene, texcoord + float2(-3, 0) * texel.xy);
	float4 t3 = tex2D(scene, texcoord + float2(-4, 0) * texel.xy);
	float4 t4 = tex2D(scene, texcoord + float2(1, 0) * texel.xy);
	float4 t5 = tex2D(scene, texcoord + float2(2, 0) * texel.xy);
	float4 t6 = tex2D(scene, texcoord + float2(3, 0) * texel.xy);
	float4 t7 = tex2D(scene, texcoord + float2(4, 0) * texel.xy);
	return tex2D(scene, texcoord) * weights[0] + t4 * weights[1] + t0 * weights[1] + t5 * weights[2] + t1 * weights[2] + t6 * weights[3] + t2 * weights[3] + t7 * weights[4] + t3 * weights[4];
}
