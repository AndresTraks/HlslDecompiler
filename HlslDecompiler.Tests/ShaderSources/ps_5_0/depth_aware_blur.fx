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
	float t2 = 2 * sigma * sigma;
	float t3 = 0;
	[loop]
	for (int j = -radius; j <= radius; j++) {
		float2 t5 = float2((float)j * texelSize.x + i.texcoord.x, i.texcoord.y);
		float t6 = depth.Sample(linearSampler, t5).x;
		if (abs(t6 - t0) > 0.00999999978) {
			continue;
		}
		float t7 = exp((float)(j * -j) / t2);
		float t8 = t7 * weights[(uint)abs(j) >> 2][abs(j) & 3];
		float4 t9 = source.Sample(linearSampler, t5);
		t1 += t8 * t9;
		t3 += t8;
	}
	float4 t10 = source.Sample(linearSampler, i.texcoord);
	return t3 > 0 ? t1 / t3 : t10;
}
