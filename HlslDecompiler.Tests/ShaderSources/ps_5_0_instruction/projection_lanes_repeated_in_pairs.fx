float2 viewport;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
	float4 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = i.texcoord.xyxy * viewport.xyxy;
	r0 = r0 / i.texcoord.w;
	r1.xy = i.texcoord1.xy;
	r1.zw = i.texcoord2.xy;
	r0 = -(r0) + r1;
	r1.x = r0.w * r0.x;
	o.x = r0.y * r0.z + -(r1.x);
	r0.x = dot(r0.xy, r0.xy);
	r0.y = dot(r0.zw, r0.zw);
	o.yz = sqrt(r0.xy);
	o.w = 1;

	return o;
}
