cbuffer C : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i_ = 0; i_ < 6; i_++) {
		t0 += tex.Sample(s, i_ * texel + i.texcoord);
	}
	return 0.166666672 * t0;
}
