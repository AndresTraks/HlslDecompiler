float2 texel;
float weights[4];

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int j = 0; j < 4; j++) {
		t0 += src.Sample(s, float2(0, 2 * j - 3) * texel + i.texcoord) * weights[j];
	}
	return t0;
}
