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
	int t1 = -radius;
	float t2 = dot(sigma.xx, sigma.xx);
	float4 t3 = 0;
	float t4 = 0;
	[loop]
	while (radius >= t1) {
		float2 t5 = float2((float)t1 * texelSize.x + i.texcoord.x, i.texcoord.y);
		float t6 = depth.Sample(linearSampler, t5).x;
		if (abs(t6 - t0) > 0.00999999978) {
			t1 = t1 + 1;
			continue;
		}
		float t7 = weights[(uint)abs(t1) >> 2][abs(t1) & 3];
		float t8 = exp((float)(t1 * -t1) / t2);
		float t9 = t7 * t8;
		float4 t10 = source.Sample(linearSampler, t5);
		t1 = t1 + 1;
		t3 = t3 + t9 * t10;
		t4 = t4 + t7 * t8;
	}
	float4 t11 = source.Sample(linearSampler, i.texcoord);
	return t4 > 0 ? t3 / t4 : t11;
}
