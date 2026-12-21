Texture2D<int> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r0.x = ids.Load(r0.xyz).x;
	r0.x = r0.x != 0 && r0.x != -1 ? 31 - firstbithigh(r0.x) : -1;
	r0.y = -(r0.x) + 31;
	r0.x = (r0.x == -1) ? -1 : 0;
	r0.y = asint((float)(uint)r0.y);
	r0.x = (r0.x != 0) ? 1333788672 : r0.y;
	o.xy = asfloat(r0.xx) * float2(0.03125, 3);
	o.zw = float2(0, 1);

	return o;
}
