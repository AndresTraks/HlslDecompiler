cbuffer cb : register(b0)
{
	float2 stepUv;
	float stepLen;
};

SamplerState s;
Texture2D<float> density;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float3 r0;
	float4 r1;
	r0.xy = texcoord.xy + stepUv.xy;
	r0.x = density.Sample(s, r0.xy).x;
	r0.x = -(r0.x) * stepLen;
	r0.x = r0.x * 1.44269502;
	r0.x = exp2(r0.x);
	r0.y = density.Sample(s, texcoord.xy).x;
	r0.y = -(r0.y) * stepLen;
	r0.y = r0.y * 1.44269502;
	r0.y = exp2(r0.y);
	r0.x = r0.x * r0.y;
	r0.yz = stepUv.xy * float2(2, 2) + texcoord.xy;
	r0.y = density.Sample(s, r0.yz).x;
	r0.y = -(r0.y) * stepLen;
	r0.y = r0.y * 1.44269502;
	r0.y = exp2(r0.y);
	r0.x = r0.y * r0.x;
	r1 = stepUv.xyxy * float4(3, 3, 4, 4) + texcoord.xyxy;
	r0.y = density.Sample(s, r1.xy).x;
	r0.z = density.Sample(s, r1.zw).x;
	r0.yz = -(r0.yz) * stepLen;
	r0.yz = r0.yz * float2(1.44269502, 1.44269502);
	r0.z = exp2(r0.z);
	r0.y = exp2(r0.y);
	r0.x = r0.y * r0.x;
	r0.x = r0.z * r0.x;
	r0.yz = stepUv.xy * float2(5, 5) + texcoord.xy;
	r0.y = density.Sample(s, r0.yz).x;
	r0.y = -(r0.y) * stepLen;
	r0.y = r0.y * 1.44269502;
	r0.y = exp2(r0.y);
	o = r0.y * r0.x;

	return o;
}
