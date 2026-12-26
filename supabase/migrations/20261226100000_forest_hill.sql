-- Only the forest's branch to Meteor Hill changes. Existing reservations
-- retain their destinations. The unused 5 percentage points end the chain.
update game.place_route
 set numerator=500,denominator=10000
 where source='forest' and target='hill' and kind='route';
