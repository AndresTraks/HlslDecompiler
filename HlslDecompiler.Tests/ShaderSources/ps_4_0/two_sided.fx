float3 lightDirection;
float3 viewPosition;

struct PS_IN
{
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = saturate(dot(faceforward(normalize(i.normal), -(viewPosition - i.texcoord), i.normal), -lightDirection));
	return float4(t0 * i.color, 1);
}
