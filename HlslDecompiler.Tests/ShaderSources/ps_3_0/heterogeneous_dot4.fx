float4 gConstant4;
float4 gConstant5;
float gPower;
float3 gA;
float3 gB;
float3 gC;
float3 gD;
float3 gE;
float3 gF;
float3 gG;
float3 gH;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = texcoord * saturate(pow(float4(dot(gA, gB), dot(gC, gD), dot(gE, gF), dot(gG, gH)), gPower));
	return float4(dot(gConstant4, t0), dot(gConstant5, t0), 0, 0);
}
