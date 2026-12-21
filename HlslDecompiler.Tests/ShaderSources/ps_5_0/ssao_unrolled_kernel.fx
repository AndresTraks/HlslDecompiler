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
	float2 t0 = noiseTex.SampleLevel(pointClamp, i.texcoord * noiseScale, 0).xy;
	float4 t1 = float4(float2(2, -2) * i.texcoord + float2(-1, 1), depthTex.SampleLevel(pointClamp, i.texcoord, 0).x, 1);
	float3 t2 = mul(t1, invProj).xyz / mul(t1, invProj).w;
	float3 t3 = normalTex.SampleLevel(pointClamp, i.texcoord, 0).xyz;
	float3 t4 = normalize(2 * t3 - 1);
	float3 t5 = normalize(float3(-t4.xy * dot(t0, t4.xy) + t0, -t4.z * dot(t0, t4.xy)));
	float3 t6 = cross(t4, t5);
	float t7 = 0;
	[unroll]
	for (int i_ = 0; i_ < 16; i_++) {
		float3 t8 = (t5 * kernel[i_].x + t6 * kernel[i_].y + t4 * kernel[i_].z) * radius + t2;
		float t9 = dot(float4(t8, 1), transpose(proj)[3]);
		float2 t10 = float2(0.5, -0.5) * (mul(float4(t8, 1), (float4x2)proj) / t9) + 0.5;
		float2 t11 = float2(2, -2) * t10 + float2(-1, 1);
		float t12 = depthTex.SampleLevel(pointClamp, t10, 0).x;
		float t13 = dot(float4(t11, t12, 1), transpose(invProj)[2]) / dot(float4(t11, t12, 1), transpose(invProj)[3]);
		t7 += smoothstep(0, 1, radius / abs(t2.z - t13)) * step(t13, t8.z - 0.0250000004);
	}
	return -0.0625 * t7 + 1;
}
