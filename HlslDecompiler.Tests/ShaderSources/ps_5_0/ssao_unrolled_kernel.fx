cbuffer C : register(b0)
{
	float4x4 proj;
	float4x4 invProj;
	float4 kernel[16];
	float radius;
	float2 noiseScale;
};

SamplerState pointClamp;
Texture2D<float> depthTex;
Texture2D normalTex;
Texture2D<float2> noiseTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float main(PS_IN i) : SV_Target
{
	float t0 = depthTex.SampleLevel(pointClamp, i.texcoord, 0).x;
	float4 t1 = mul(float4(float2(2, -2) * i.texcoord + float2(-1, 1), t0, 1), invProj);
	float3 t2 = t1.xyz / t1.w;
	float2 t3 = noiseTex.SampleLevel(pointClamp, i.texcoord * noiseScale, 0).xy;
	float3 t4 = normalTex.SampleLevel(pointClamp, i.texcoord, 0).xyz;
	float3 t5 = normalize(2 * t4 - 1);
	float3 t6 = normalize(float3(-t5.xy * dot(t3, t5.xy) + t3, -t5.z * dot(t3, t5.xy)));
	float3 t7 = cross(t5, t6);
	float t8 = 0;
	[unroll]
	for (int i_ = 0; i_ < 16; i_++) {
		float3 t9 = (t6 * kernel[i_].x + t7 * kernel[i_].y + t5 * kernel[i_].z) * radius + t2;
		float t10 = dot(float4(t9, 1), transpose(proj)[3]);
		float2 t11 = float2(0.5, -0.5) * (mul(float4(t9, 1), (float4x2)proj) / t10) + 0.5;
		float2 t12 = float2(2, -2) * t11 + float2(-1, 1);
		float t13 = depthTex.SampleLevel(pointClamp, t11, 0).x;
		float t14 = dot(float4(t12, t13, 1), transpose(invProj)[2]) / dot(float4(t12, t13, 1), transpose(invProj)[3]);
		t8 += smoothstep(0, 1, radius / abs(t2.z - t14)) * step(t14, t9.z - 0.0250000004);
	}
	return -0.0625 * t8 + 1;
}
