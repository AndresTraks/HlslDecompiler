cbuffer Blur : register(b0)
{
	float2 texelSize;
	int radius;
	float sigma;
	float4 weights[4];
};

SamplerState linearSampler;
Texture2D source;
Texture2D depth;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = depth.Sample(linearSampler, i.texcoord).x;
	if (t0 >= 1) {
		discard;
	}
	float4 t1 = 0;
	float t2 = dot(sigma.xx, sigma.xx);
	float t3 = 0;
	[loop]
	for (int t4 = -radius; radius >= t4; t4++) {
		float2 t5 = float2((float)t4 * texelSize.x + i.texcoord.x, i.texcoord.y);
		float t6 = depth.Sample(linearSampler, t5).x;
		if (abs(t6 - t0) > 0.00999999978) {
			continue;
		}
		float t7 = weights[(uint)abs(t4) >> 2][abs(t4) & 3];
		float t8 = exp((float)(t4 * -t4) / t2);
		float t9 = t7 * t8;
		float4 t10 = source.Sample(linearSampler, t5);
		t1 += t9 * t10;
		t3 += t7 * t8;
	}
	float4 t11 = source.Sample(linearSampler, i.texcoord);
	return t3 > 0 ? t1 / t3 : t11;
}
