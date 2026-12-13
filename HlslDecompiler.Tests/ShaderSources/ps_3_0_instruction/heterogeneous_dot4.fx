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
	float4 o;

	float4 r0;
	float4 r1;
	r0.xyz = gA.xyz;
	r0.x = dot(r0.xyz, gB.xyz);
	r0.x = log2(r0.x);
	r1.xyz = gC.xyz;
	r1.x = dot(r1.xyz, gD.xyz);
	r0.y = log2(r1.x);
	r1.xyz = gE.xyz;
	r1.x = dot(r1.xyz, gF.xyz);
	r0.z = log2(r1.x);
	r1.xyz = gG.xyz;
	r1.x = dot(r1.xyz, gH.xyz);
	r0.w = log2(r1.x);
	r0 = r0 * gPower.x;
	r1.x = saturate(exp2(r0.x));
	r1.y = saturate(exp2(r0.y));
	r1.z = saturate(exp2(r0.z));
	r1.w = saturate(exp2(r0.w));
	r0 = r1 * texcoord;
	o.x = dot(gConstant4, r0);
	o.y = dot(gConstant5, r0);
	o.zw = 0;

	return o;
}
