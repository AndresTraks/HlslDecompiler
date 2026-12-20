sampler2D s;

struct VS_IN
{
	float4 position : POSITION;
	float2 texcoord : TEXCOORD;
};

float4 main(VS_IN i) : POSITION
{
	return i.position + tex2Dlod(s, float4(i.texcoord.xyy, 0));
}
