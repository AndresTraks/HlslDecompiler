cbuffer Parallax : register(b0)
{
	float heightScale;
	uint stepCount;
};

SamplerState samp;
Texture2D heightMap;
Texture2D albedo;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 viewtangent : VIEWTANGENT;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = float3(1 / (float)stepCount, i.viewtangent.xy / max(abs(i.viewtangent.z), 0.0000999999975) * heightScale.xx);
	float2 t1 = i.texcoord;
	float2 t2 = 1;
	float t3 = 1;
	for (uint t4 = 0; t4 < stepCount; t4++) {
		float t5 = heightMap.SampleLevel(samp, t1, 0).x;
		if (t5 >= t3) {
			t1 = t1;
			t2.y = t2.x;
			t2.x = t5;
			break;
		}
		t1 += t0.x * -t0.yz;
		t2.y = t2.x;
		t2.x = t5;
		t3 -= t0.x;
	}
	float t6 = (t2.x - t3) / max(t2.x - t3 - (t2.y - (t0.x + t3)), 0.00000999999975);
	return albedo.Sample(samp, lerp(t0.x * t0.yz + t1, t1, t6));
}
