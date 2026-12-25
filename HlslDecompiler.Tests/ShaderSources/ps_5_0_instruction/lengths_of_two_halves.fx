float4 a;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	r0 = i.texcoord + -(i.texcoord1);
	r1.x = dot(r0.xy, r0.xy);
	r1.z = dot(r0.zw, r0.zw);
	r1.xy = sqrt(r1.xz);
	o.xy = a.xx / r1.xy;
	o.w = 1;
	r0.x = r0.w * r0.x;
	o.z = r0.y * r0.z + -(r0.x);

	return o;
}
